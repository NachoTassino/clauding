using System;
using System.Collections.Generic;
using System.IO;

namespace Core
{
    // What he is made better with, in the pods of the portal's room (see Pods). A new one is a row here, its line in texts/en.txt, and what it does
    // where that happens: what he feels and how he moves, in Player; the rest, in App (Better.cs)
    public sealed class Perk
    {
        public string id, name, about, cost = "", icon; public int most = 1; public uint hue;      // cost: what it takes in exchange; most: how many times he can have it; icon: nine by nine
        const uint Guards = 0x7fd8ff, Body = 0xff6a7a, Moves = 0xffd45a, Arms = 0xff9a4a, Harms = 0xff5038, Digs = 0xb8f070, Matter = 0xc890ff; const int Always = 99;

        public static readonly Perk
            Fireproof = new Perk { id = "ignifugo", hue = Guards, name = "Traje ignífugo", about = "El fuego no te daña", cost = "La lava sí", icon = "....#..../...##..../..###.#../..#####../.###.###./.##...##./.##.#.##./..#####../...###..." },
            Sealed = new Perk { id = "sellado", hue = Guards, name = "Traje sellado", about = "Ni el ácido ni su vapor te dañan", cost = "El ácido molecular sí", icon = "....#..../...###.../...###.../..#####../..#.###../.##.####./.##..###./..#####../...###..." },
            Plated = new Perk { id = "antiexplosiva", hue = Guards, name = "Placa antiexplosiva", about = "Las explosiones no te dañan", cost = "Te empujan igual, y el fuego que dejan quema", icon = "#########/#.......#/#.#.#.#.#/#..###..#/#.#####.#/#..###..#/.#.#.#.#./..#...#../...###..." },
            Insulated = new Perk { id = "aislante", hue = Guards, name = "Suela aislante", about = "La electricidad no te daña", icon = ".....##../....##.../...##..../..#####../....##.../...##..../..##...../........./#########" },
            Live = new Perk { id = "bobina", hue = Guards, name = "Bobina viva", about = "La electricidad no te daña, y electrizás el metal y los líquidos que tenés cerca", cost = "Encendés la pólvora y los barriles", icon = "#...#...#/.#..#..#./..#.#.#../...###.../#########/...###.../..#.#.#../.#..#..#./#...#...#" },
            Armoured = new Perk { id = "blindaje", hue = Guards, name = "Blindaje de contacto", about = "Los golpes de cerca no te dañan", icon = "#########/##.....##/#.#...#.#/#..#.#..#/#...#...#/#..#.#..#/.##...##./..#...#../...###..." },
            Repulsor = new Perk { id = "repulsor", hue = Guards, most = 3, name = "Campo repulsor", about = "Desvía los proyectiles enemigos a menos de 50 celdas", cost = "Los que llegan dañan 26 % más", icon = "..#####../.#.....#./#..###..#/#.#...#.#/#.#.#.#.#/#.#...#.#/#..###..#/.#.....#./..#####.." },
            Thick = new Perk { id = "espeso", hue = Guards, name = "Aire espeso", about = "Los proyectiles van a la mitad de velocidad cerca tuyo", cost = "Los tuyos también", icon = "##..##..#/..##..##./........./##..##..#/..##..##./........./##..##..#/..##..##./........." },
            Anchor = new Perk { id = "ancla", hue = Guards, name = "Ancla", about = "Ni las criaturas ni las explosiones te empujan", icon = "...###.../...#.#.../...###.../....#..../..#####../....#..../#...#...#/##..#..##/..#####.." },
            Organ = new Perk { id = "organo", hue = Body, most = 3, name = "Órgano extra", about = "50 más de vida máxima", icon = ".##...##./####.####/#########/#########/.#######./..#####../...###.../....#..../........." },
            Legs = new Perk { id = "piernas", hue = Moves, most = 2, name = "Piernas hidráulicas", about = "Corrés 40 % más rápido", icon = "...###.../...###.../...##..../..##...../.##....../..##...../...##..../...####../...####.." },
            Nozzle = new Perk { id = "tobera", hue = Moves, most = 2, name = "Tobera ancha", about = "Subís 75 % más rápido con el jetpack", cost = "Caés 40 % más rápido", icon = "..#####../..#...#../...###.../..#####../.#######./#########/..#.#.#../.#..#..#./#...#...#" },
            Tank = new Perk { id = "tanque", hue = Moves, most = 3, name = "Tanque doble", about = "El jetpack dura el doble", cost = "Tarda el doble en llenarse", icon = ".##...##./####.####/#..#.#..#/####.####/####.####/#..#.#..#/####.####/####.####/.##...##." },
            Souls = new Perk { id = "almas", hue = Moves, name = "Combustible de almas", about = "Cada muerte cercana devuelve jetpack", icon = "..#####../.#######./.#..#..#./.#..#..#./.###.###./..#####../..#.#.#../....#..../...###..." },
            Gills = new Perk { id = "branquias", hue = Moves, name = "Branquias", about = "No te falta nunca el aire, y nadás 20 % más rápido", icon = "........./#..####../##.#...#./####.#..#/###....##/####....#/##.#...#./#..####../........." },
            Lead = new Perk { id = "plomo", hue = Moves, name = "Pies de plomo", about = "Caer no te daña, y aplasta lo que tenés debajo", cost = "Saltás 20 % menos", icon = "....#..../....#..../..#.#.#../...###.../....#..../........./#########/#########/#.#.#.#.#" },
            Overload = new Perk { id = "sobrecarga", hue = Arms, most = 2, name = "Sobrecarga", about = "Tus armas esperan y recargan 20 % menos, y ganan 30 de energía por segundo", icon = "....##.../...##..../..##...../.######../....##.../...##..../..##...../.##....../........." },
            Guided = new Perk { id = "guiado", hue = Arms, name = "Pulso guiado", about = "Tus disparos se curvan hacia el enemigo", icon = "...###.../..#...#../.#.....#./#...#...#/#..###..#/#...#...#/.#.....#./..#...#../...###..." },
            Bouncy = new Perk { id = "rebote", hue = Arms, name = "Rebote", about = "Tus disparos rebotan 3 veces más y duran 1 s más", cost = "También los que excavan", icon = "#......../.#.....#./..#...#.#/...#.#..#/....#..../........./#########/........./........." },
            Rail = new Perk { id = "acelerador", hue = Arms, name = "Acelerador lineal", about = "Tus disparos van 75 % más rápido", icon = "#..#..#../.#..#..#./..#..#..#/...#..#../..#..#..#/.#..#..#./#..#..#../........./........." },
            Focused = new Perk { id = "ajustado", hue = Arms, most = 3, name = "Cañón ajustado", about = "25 grados menos de dispersión y 12 más de daño", cost = "2 pasos más de espera entre disparos", icon = "....#..../....#..../....#..../........./###.#.###/........./....#..../....#..../....#...." },
            Echo = new Perk { id = "eco", hue = Arms, most = 2, name = "Eco", about = "La mitad de las veces el disparo sale doble", cost = "Los proyectiles te dañan 25 % más", icon = "##......./###..##../####.###./####.####/####.####/####.####/####.###./###..##../##......." },
            Harvest = new Perk { id = "cosecha", hue = Arms, name = "Cosecha", about = "Cada muerte cercana recarga tus armas", icon = "..####.../.#....#../#......#./.......#./#....###./##...#.../.#.####../..#....../.#......." },
            Weak = new Perk { id = "debil", hue = Harms, most = 3, name = "Punto débil", about = "Uno de cada diez disparos hace 5 veces más daño", icon = "...###.../..#####../.#..#..#./.#..#..#./.###.###./..#####../...#.#.../...###.../........." },
            Point = new Perk { id = "quemarropa", hue = Harms, most = 2, name = "A quemarropa", about = "Con un enemigo a menos de 56 celdas, 40 % más de disparos hacen 5 veces más daño", icon = "........./#......../.##.....#/.###..###/.########/.###..###/.##.....#/#......../........." },
            Edge = new Perk { id = "limite", hue = Harms, most = 3, name = "Al límite", about = "Con 25 de vida o menos, tus disparos hacen el triple de daño", icon = "........./.##...##./####.####/###.#####/####.####/.##.####./..##.##../...#.#.../....#...." },
            Glass = new Perk { id = "vidrio", hue = Harms, name = "Núcleo de vidrio", about = "Tus disparos hacen 5 veces más daño y rompen más", cost = "Tu vida máxima baja a la mitad", icon = "....#..../...#.#.../..#.#.#../.#.#...#./#.#.....#/.#.....#./..#...#../...#.#.../....#...." },
            Crown = new Perk { id = "corona", hue = Harms, name = "Corona ardiente", about = "Lastimás lo que te toca, más cuanto menos vida te queda", icon = "#...#...#/#..###..#/##.###.##/#########/#########/.#######./........./.#######./........." },
            Payback = new Perk { id = "represalia", hue = Harms, name = "Represalia", about = "Cuando te hieren, una onda daña 150 a todos los que tenés cerca", icon = "....#..../.#..#..#./..#...#../....#..../##.###.##/....#..../..#...#../.#..#..#./....#...." },
            Corpses = new Perk { id = "cadaveres", hue = Harms, name = "Cadáveres inestables", about = "Los enemigos estallan al morir. A vos las explosiones no te dañan", cost = "Rompe el lugar", icon = "......#../.....#.#./....#..../..#####../.#######./.#.#####./.#.#####./.#######./..#####.." },
            Greed = new Perk { id = "codicia", hue = Digs, most = 2, name = "Codicia", about = "El oro vale el doble", icon = "...###.../..#...#../.#..#..#./.#.###.#./.#..#..#./.#.###.#./.#..#..#./..#...#../...###..." },
            Magnet = new Perk { id = "iman", hue = Digs, most = 3, name = "Imán de oro", about = "El oro en polvo viene a vos desde más lejos", icon = "###...###/###...###/........./###...###/###...###/###...###/####.####/.#######./..#####.." },
            Gamble = new Perk { id = "apuesta", hue = Digs, most = Always, name = "Apuesta", about = "Dos mejoras al azar, ahora", cost = "No sabés cuáles", icon = "#########/#.......#/#.#...#.#/#.......#/#...#...#/#.......#/#.#...#.#/#.......#/#########" },
            Frost = new Perk { id = "helado", hue = Matter, name = "Aliento helado", about = "Los líquidos cercanos se congelan, y el fuego no te daña", cost = "Podés quedar atrapado en el hielo", icon = "....#..../.#..#..#./..#.#.#../...###.../#########/...###.../..#.#.#../.#..#..#./....#...." },
            Solvent = new Perk { id = "disolvente", hue = Matter, name = "Disolvente", about = "Los polvos cercanos se deshacen, menos el de oro", cost = "También los que te servían", icon = "#.#.#.#.#/.#.#.#.#./#.#.#.#.#/........./..#...#../........./....#..../........./........." },
            Conductor = new Perk { id = "conductor", hue = Matter, name = "Conductor", about = "Tus disparos electrizan el metal y los líquidos donde pegan", cost = "Esa electricidad también te alcanza", icon = "##......./.##....#./..##..#../...###.../..####.../.##.##.../##...##../......##./.......##" };

        public static readonly Perk[] All = { Fireproof, Sealed, Plated, Insulated, Live, Armoured, Repulsor, Thick, Anchor, Organ, Legs, Nozzle, Tank, Souls, Gills, Lead, Overload, Guided, Bouncy, Rail, Focused, Echo, Harvest, Weak, Point, Edge, Glass, Crown, Payback, Corpses, Greed, Magnet, Gamble, Frost, Solvent, Conductor };
        public static Perk Of(string id) => Array.Find(All, p => p.id == id);
    }

    // those he has, and how many times each
    public sealed class Perks
    {
        readonly Dictionary<Perk, int> all = new Dictionary<Perk, int>(); public readonly List<Perk> order = new List<Perk>();
        public int this[Perk p] => all.Count > 0 && all.TryGetValue(p, out int n) ? n : 0;
        public bool Has(Perk p) => this[p] > 0;
        public bool Any => all.Count > 0;
        public void Clear() { all.Clear(); order.Clear(); }
        public void Add(Perk p) { int n = this[p]; if (n == 0) order.Add(p); all[p] = n + 1; }
        public void Drop(Perk p) { int n = this[p] - 1; if (n > 0) all[p] = n; else { all.Remove(p); order.Remove(p); } }
        // so many different ones of those he can still take
        public List<Perk> Offer(int many, Random dice, Perk but = null)
        {
            var left = new List<Perk>(Perk.All); left.RemoveAll(p => p == but || this[p] >= p.most); var some = new List<Perk>();
            for (; many > 0 && left.Count > 0; many--) { int k = dice.Next(left.Count); some.Add(left[k]); left.RemoveAt(k); } return some;
        }
        public void Write(BinaryWriter w) { w.Write(order.Count); foreach (var p in order) { w.Write(p.id); w.Write(all[p]); } }
        public void Read(BinaryReader r) { Clear(); for (int n = r.ReadInt32(); n > 0; n--) { var p = Perk.Of(r.ReadString()); int k = r.ReadInt32(); if (p == null || k < 1) continue; order.Add(p); all[p] = Math.Min(k, p.most); } }
    }
}
