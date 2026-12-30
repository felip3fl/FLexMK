namespace Placar;

sealed record PlayerInput(string Character, string Alias, double[] Counts)
{
    public Player ToPlayer(int count) => new(Profile.CharacterName(Character) ?? "Não identificado", Alias ?? "", Number(0), Number(1), count == 2 ? 0 : Number(2));
    int Number(int index)
    {
        double value = Counts[index];
        if (!double.IsInteger(value) || value < 0 || value > 999)
            throw new InvalidDataException("Preencha as colocações com números inteiros de 0 a 999.");
        return (int)value;
    }
}
