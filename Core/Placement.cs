namespace Placar;

public record Placement(int Count, int Weight)
{
    public int Points => Count * Weight;
}
