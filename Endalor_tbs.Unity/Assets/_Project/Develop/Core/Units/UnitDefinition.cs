namespace Endalor.Core.Units
{
    /// <summary>Неизменяемые данные типа юнита из JSON. Вид (префаб, иконка) ссылается на них по Id.</summary>
    public sealed class UnitDefinition
    {
        public UnitDefinition(string id, int tier, int hp, int attack, UnitSize size, int initiative)
        {
            Id = id;
            Tier = tier;
            Hp = hp;
            Attack = attack;
            Size = size;
            Initiative = initiative;
        }

        public string Id { get; }

        public int Tier { get; }

        public int Hp { get; }

        public int Attack { get; }

        public UnitSize Size { get; }

        public int Initiative { get; }

        public override string ToString() => $"{Id} (тир {Tier}, HP {Hp}, атака {Attack}, размер {(int)Size}, инициатива {Initiative})";
    }
}
