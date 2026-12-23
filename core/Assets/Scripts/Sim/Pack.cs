using System;

namespace Core
{
    // Something he carries that is no weapon and goes in none
    public sealed class Item
    {
        public string name, about;
        public static readonly Item Rock = new Item { name = "Roca", about = "Clic derecho: tirarla. Rompe vidrio y empuja objetos" };
    }

    public enum Place { Arm, Item, Bag, Slot }

    // One place of what he carries; of a weapon's slots, `of` says which weapon's
    public readonly struct Spot
    {
        public readonly Place place; public readonly int index, of;
        public Spot(Place place, int index, int of = 0) { this.place = place; this.index = index; this.of = of; }
        public bool Is(Spot b) => place == b.place && index == b.index && of == b.of;
    }

    // What he carries: four weapons, four items at hand, and the backpack, where anything goes but weapons
    public sealed class Pack
    {
        public readonly Weapon[] arms = new Weapon[4];
        public readonly Item[] items = new Item[4];
        public readonly object[] bag = new object[16];

        public object this[Spot s]
        {
            get => s.place switch { Place.Arm => arms[s.index], Place.Item => items[s.index], Place.Bag => bag[s.index], _ => arms[s.of]?.slots[s.index] };
            private set
            {
                switch (s.place)
                {
                    case Place.Arm: arms[s.index] = (Weapon)value; break;
                    case Place.Item: items[s.index] = (Item)value; break;
                    case Place.Bag: bag[s.index] = value; break;
                    default: arms[s.of].slots[s.index] = (Projectile)value; arms[s.of].next = 0; break;      // it begins again from the first
                }
            }
        }

        static bool Fits(object thing, Place place) => place switch { Place.Arm => thing is Weapon, Place.Item => thing is Item, Place.Bag => !(thing is Weapon), _ => thing is Projectile };

        public bool May(Spot from, Spot to) => this[from] != null && !from.Is(to) && Fits(this[from], to.place) && (this[to] == null || Fits(this[to], from.place));

        // what is in one place goes to the other, and what was there comes back; false when either has no business where it would go
        public bool Move(Spot from, Spot to)
        {
            if (!May(from, to)) return false;
            (this[from], this[to]) = (this[to], this[from]);
            return true;
        }

        // something found: at hand if there is room, or else in the backpack
        public bool Take(Item thing)
        {
            int at = Array.IndexOf(items, null);
            if (at >= 0) { items[at] = thing; return true; }
            at = Array.IndexOf(bag, null);
            if (at >= 0) bag[at] = thing;
            return at >= 0;
        }
    }
}
