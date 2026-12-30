using System.Diagnostics;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using System.Runtime.InteropServices.WindowsRuntime;

namespace Placar;

static class PhotoReader
{
    public static async Task<byte[]> Decode(byte[] data)
    {
        if(data.Length<12 || !data.AsSpan(4,4).SequenceEqual("ftyp"u8)) return data;
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".heic");
        try{
            await File.WriteAllBytesAsync(path,data);
            var info=new ProcessStartInfo("ffmpeg.exe"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,
                ArgumentList={"-nostdin","-loglevel","error","-protocol_whitelist","file","-f","mov","-i",path,"-frames:v","1","-c:v","png","-f","image2pipe","pipe:1"}};
            using var process=Process.Start(info);
            using var buffer=new MemoryStream();
            await process.StandardOutput.BaseStream.CopyToAsync(buffer);
            await process.WaitForExitAsync();
            if(process.ExitCode!=0) throw new InvalidDataException("Falha ao ler HEIC com FFmpeg.");
            return buffer.ToArray();
        }finally{File.Delete(path);}
    }

    static readonly byte[] patterns=File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"patterns.bin"));
    record Box(int X,int Y,int W,int H,double Confidence);
    public static async Task<Player[]> Read(byte[] data)
    {
        using var stream=new MemoryStream(data).AsRandomAccessStream();
        var decoder=await BitmapDecoder.CreateAsync(stream);
        const int width=900;
        int height=(int)(900.0*decoder.OrientedPixelHeight/decoder.OrientedPixelWidth);
        if(height>2500 || height<200) return [];
        var pixels=(await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore,
            new BitmapTransform{ScaledWidth=width,ScaledHeight=(uint)height},ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.DoNotColorManage)).DetachPixelData();
        byte[] gray=new byte[width*height];
        for(int i=0;i<gray.Length;i++) gray[i]=Math.Max(pixels[4*i],Math.Max(pixels[4*i+1],pixels[4*i+2]));

        // Correlação normalizada para compensar diferenças de brilho entre telas.
        double Compare(int pattern,int x,int y,int w,int h,int step=1){
            if(x<0||y<0||x+w>width||y+h>height)return -1;
            double a=0,b=0,aa=0,bb=0,ab=0,n=0;
            for(int j=0;j<24;j+=step){
                int offset=(y+(2*j+1)*h/48)*width+x;
                for(int i=0;i<16;i+=step){
                    int u=patterns[384*pattern+j*16+i],v=gray[offset+(2*i+1)*w/32];
                    a+=u;b+=v;aa+=u*u;bb+=v*v;ab+=u*v;n++;
                }
            }
            if(bb*n-b*b<225*n*n)return -1;
            return (ab*n-a*b)/Math.Sqrt((aa*n-a*a)*(bb*n-b*b));
        }
        List<Box> hits=[];
        for(int h=48;h<=Math.Min(height/2,240);h+=Math.Max(3,h/20))
        for(int w=h*6/10;w<=h*11/10;w+=Math.Max(3,h/16))
        for(int y=height/5;y+h<=height;y+=Math.Max(2,h/35))
        for(int x=0;x+w*3/2<width;x+=Math.Max(2,w/30)){
            if(gray[(y+h/6)*width+x+w*85/100]<115 || gray[(y+h/2)*width+x+w*85/100]<105)continue;
            if(Compare(0,x,y,w,h,3)<.40)continue;
            double score=Compare(0,x,y,w,h);
            if(score>.46)hits.Add(new(x,y,w,h,score));
        }
        List<Box> columns=[];
        foreach(var box in hits.OrderByDescending(b=>b.Confidence)){
            if(columns.Any(b=>Math.Abs(b.X-box.X)<b.W))continue;
            if(columns.Count>0 && Math.Abs(columns[0].Y-box.Y)>columns[0].H/2)continue;
            columns.Add(box);
        }
        
        if(columns.Count is <2 or >4)return [];
        var engine=OcrEngine.TryCreateFromUserProfileLanguages();
        async Task<string> Ocr(int x,int y,int w,int h,bool dark){
            if(engine==null)return "";
            byte[] bytes=new byte[240*108];
            Array.Fill(bytes,(byte)255);
            for(int j=0;j<80;j++)for(int i=0;i<200;i++){
                int k=(y+j*h/80)*width+x+i*w/200;
                if(k>=0&&k<gray.Length)bytes[(j+14)*240+20+i]=(byte)Math.Clamp((dark?gray[k]-70:210-gray[k])*3,0,255);
            }
            using var bitmap=SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(),BitmapPixelFormat.Gray8,240,108);
            return (await engine.RecognizeAsync(bitmap)).Text.Trim();
        }
        List<Player> players=[];
        foreach(var box in columns.OrderBy(b=>b.X)){
            int x=box.X,y=box.Y,w=box.W,h=box.H;
            int[] counts=new int[3];
            for(int row=0;row<3;row++){
                int left=x+w*122/100,top=y+row*h/3;
                double best=.53;
                int value=-1;
                for(int scale=85;scale<=115;scale+=5)
                for(int p=1;p<=3;p++)
                for(int dx=-w/7;dx<=w/7;dx+=2)
                for(int dy=-h/14;dy<=h/14;dy+=2){
                    var score=Compare(p,left+dx,top+dy,w*55*scale/10000,h*32/100);
                    if(score>best){best=score;value=p;}
                }
                var digits=new string((await Ocr(left-w/20,top,w*65/100,h/3,false)).Where(char.IsAsciiDigit).ToArray());
                if(digits.Length==2 && best<.76)value=int.Parse(digits);
                counts[row]=value;
            }
            string name=await Ocr(x+w/4,y-h/3,w*12/10,h/3,true);
            double confidence=.51;
            for(int scale=85;scale<=115;scale+=5)
            for(int p=4;p<=6;p++)
            for(int dx=-w/5;dx<=w/5;dx++)
            for(int dy=-h/12;dy<=h/12;dy++){
                double score=Compare(p,x+w*3/10+dx,y-h*30/100+dy,w*11*scale/1000,h*28/100);
                if(score>confidence){confidence=score;name=new[]{"Wario","Yoshi","Toad"}[p-4];}
            }
            players.Add(new(name,"",counts[0],counts[1],counts[2]));
        }
        return players.ToArray();
    }
}


