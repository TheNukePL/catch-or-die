using System.Drawing;

namespace CatchOrDie
{
    public enum ItemKind { Apple, Coin, Crystal, Trash, Bomb, Magnet, Clock }

    // один падающий предмет. бомба и мусор отнимают жизнь,
    // магнит и часы не дают очков а просто бонусы
    public class Item
    {
        public const int Size = 48;
        public const float Accel = 0.15f;        // ускорение падения
        public const float MaxFallSpeed = 10f;

        public ItemKind Kind;
        public Rectangle Bounds;
        public float Speed;

        public Item(ItemKind kind, int x, int y, int speed)
        {
            Kind = kind;
            Bounds = new Rectangle(x, y, Size, Size);
            Speed = speed;
        }

        public int Points
        {
            get
            {
                switch (Kind)
                {
                    case ItemKind.Apple: return 1;
                    case ItemKind.Coin: return 3;
                    case ItemKind.Crystal: return 5;
                    default: return 0;
                }
            }
        }

        public bool IsGood { get { return Points > 0; } }
        public bool IsBonus { get { return Kind == ItemKind.Magnet || Kind == ItemKind.Clock; } }
    }
}
