using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using Engine;
using Vector2 = Engine.Vector2;

// The small places between one structure and the next, so that a screen or two of walking always comes to something: some give, some only tell what happened there, and some are nothing but harm.
// Each is a row of Encounters: where it is, what its ground is like, and what is in it, bit by bit. One hand opens the ground of them all (Chamber), another finds the caves for those that need
// none of their own (Meet), and a third puts there what the row says (App.Furnisher.Meeting). A new one is a row
public sealed partial class Map
{
    public enum Does : byte { Rests, Hangs, Lamp, Thing, Walks, Flies, Arm, Parts, Chest, Crates, Fill, Beam }
    // one thing there is, or some: `of`, any of these (a kind of decoration, a lamp, an object, a creature); between which two parts of the place, from -1 to 1 (`pool`: of its pool); how many, and how likely.
    // faces: it looks to the far end of it. rare: how good what one takes is. low, high: of matter, how many cells from the floor on, or from the top of its pool; of what hangs or flies, how high to look from
    public sealed class Bit { public Does does; public string[] of = Array.Empty<string>(); public int[] looks; public float from, to, chance = 1, rare; public int least = 1, most = 1, low, high; public Mat mat; public bool pool, faces; }
    static Bit B(Does does, string of, float from, float to, int least = 1, int most = 1, float chance = 1, int[] looks = null, float rare = 0, bool pool = false, int low = 0, bool faces = false) => new Bit { does = does, of = of.Split('|'), from = from, to = to, least = least, most = most, chance = chance, looks = looks, rare = rare, pool = pool, low = low, faces = faces };
    static Bit Fill(Mat mat, float from, float to, int low, int high, bool pool = false, float chance = 1) => new Bit { does = Does.Fill, mat = mat, from = from, to = to, low = low, high = high, pool = pool, chance = chance };
    static Bit Beam(Mat mat, float from, float to, int low, int thick, float chance = 1) => new Bit { does = Does.Beam, mat = mat, from = from, to = to, low = low, high = thick, chance = chance };

    // often: against the others. wide, high, deep: of its hollow, and of its pool, in points. wall: built, of that; none, a cave. doors: how likely each of its two ways in. shut: behind soft earth that somebody has to dig.
    // open: it is in a cave there already is, and has no ground of its own. islet: a rock in the middle of its pool. plinth: of the stone of the portal, in the middle of it, half as wide. vein: a lump of that, in granite, in its wall
    public sealed class Encounter { public string id; public float from, to = 1, often = 1, doors = .8f, islet, plinth; public (float lo, float hi) wide, high, deep, pool = (.3f, .7f); public Mat liquid, wall, vein; public bool open, shut; public Bit[] bits; }
    const Does Rests = Does.Rests, Hangs = Does.Hangs, Lamp = Does.Lamp, Thing = Does.Thing, Walks = Does.Walks, Flies = Does.Flies;
    static Bit Gun(float from, float to, float good, float chance = 1, bool pool = false) => B(Does.Arm, "", from, to, 1, 1, chance, null, good, pool); static Bit Loot(float from, float to, int least, int most, float rare, float chance = 1, bool pool = false) => B(Does.Parts, "", from, to, least, most, chance, null, rare, pool);

    public static readonly Encounter[] Encounters =
    {
        // a lake of oil, and those who live beside it with a fire lit
        new Encounter { id = "lago de aceite", from = .04f, to = .9f, wide = (56, 74), high = (13, 17), deep = (5, 8), pool = (.34f, .74f), liquid = Mat.Oil, doors = .9f, bits = new[] {
            B(Lamp, "Lámpara de mina", .05f, .75f, 1, 2, pool: true, low: 60), B(Rests, "fogata", -.72f, -.55f), B(Rests, "chatarra|carpa", -.95f, -.75f), Gun(.72f, .86f, .35f), B(Rests, "ingeniero", .62f, .72f, chance: .6f), B(Walks, "carronero|saqueador", -.9f, -.5f, 1, 2), B(Thing, "Barril explosivo", .8f, .95f, 0, 1), B(Hangs, "trapos", -.8f, -.4f, chance: .6f) } },
        // he got as far as the rock in the middle
        new Encounter { id = "islote", from = .1f, wide = (54, 70), high = (13, 18), deep = (6, 9), pool = (.2f, .8f), islet = 7, liquid = Mat.Acid, bits = new[] {
            B(Rests, "ingeniero", .44f, .46f, looks: new[] { 0, 3, 7 }, pool: true), Gun(.55f, .57f, .6f, pool: true), B(Hangs, "estalactita", .1f, .9f, 1, 3, pool: true), B(Walks, "acaro_acido", -.95f, -.7f, 1, 2), B(Rests, "mochila", .75f, .9f, chance: .6f), B(Hangs, "musgo-luz", .2f, .8f, 1, 2, looks: new[] { 0, 3 }) } },
        // boards that hold up what came down once. They can be shot, burnt or broken; and what is over them is loose
        new Encounter { id = "techo vencido", from = .03f, to = .85f, often = 1.2f, wide = (42, 56), high = (17, 21), bits = new[] {
            Beam(Mat.Gravel, -1.2f, 1.2f, 58, 46), B(Rests, "puntal", -.6f, -.3f, looks: new[] { 0, 1, 2, 3 }), B(Rests, "puntal", .25f, .6f, looks: new[] { 0, 1, 2, 3 }), B(Rests, "derrumbe", .75f, .9f, chance: .7f), B(Rests, "cartel-mina", -.95f, -.8f, looks: new[] { 0, 3 }), Loot(-.1f, .1f, 1, 2, .3f), B(Rests, "ingeniero", -.05f, .15f, chance: .5f), B(Rests, "herramienta", -.8f, .8f, 1, 2, looks: new[] { 0, 1, 2 }), B(Lamp, "Farol portátil", -.75f, -.6f, chance: .7f) } },
        // what is in it is good, and so is what looks after it
        new Encounter { id = "caja fuerte", from = .08f, wide = (34, 44), high = (11, 13), wall = Mat.Plating, doors = .3f, bits = new[] {
            B(Does.Chest, "cofre", .5f, .7f, rare: .8f), B(Walks, "torreta", .25f, .35f), B(Walks, "torreta", .85f, .93f, chance: .5f), B(Thing, "Barril explosivo", .1f, .3f, 1, 2), B(Lamp, "Luz de emergencia", -.98f, -.9f, low: 48), B(Rests, "ingeniero", -.5f, -.2f, 1, 2), B(Rests, "taquilla", -.1f, .1f, chance: .5f), B(Thing, "Barricada", -.75f, -.5f, chance: .5f) } },
        // among those of stone, one that is not
        new Encounter { id = "las estatuas", from = .45f, often = .8f, wide = (48, 64), high = (14, 18), bits = new[] {
            B(Rests, "guardian", -.75f, -.6f), B(Rests, "guardian", .55f, .75f), B(Walks, "golem|golem_hielo|golem_cristal", -.1f, .1f), B(Rests, "pilar", -.45f, -.3f), B(Rests, "pilar", .3f, .42f), B(Rests, "losa", -.9f, .9f, 1, 2), B(Rests, "ofrenda", -.25f, .25f, 1, 2), Loot(.16f, .24f, 1, 2, .6f) } },
        // it came down through the roof, a long time ago; and something found it warm
        new Encounter { id = "cápsula tomada", from = .04f, to = .8f, wide = (54, 68), high = (14, 18), bits = new[] {
            B(Rests, "capsula", -.1f, .15f, looks: new[] { 0, 2 }), B(Rests, "huevos", -.8f, .85f, 3, 5, looks: new[] { 1, 2, 3 }), B(Hangs, "saco-luz", -.6f, .6f, 1, 2), B(Hangs, "tela", -.7f, .7f, 1, 3, looks: new[] { 2, 3, 4 }), B(Rests, "ingeniero", .4f, .55f), Gun(.5f, .7f, .4f), B(Walks, "larva", -.8f, .8f, 2, 4), B(Walks, "acaro", -.6f, .6f, 1, 3), B(Rests, "asiento", -.5f, -.3f, chance: .6f), B(Rests, "resto", -.9f, .9f, 1, 3) } },
        // gold in granite, and a machine that could not
        new Encounter { id = "la veta", from = .2f, wide = (44, 58), high = (12, 15), doors = 0, vein = Mat.Gold, bits = new[] {
            B(Rests, "perforadora", .42f, .6f, chance: .9f, faces: true), B(Rests, "ingeniero", -.2f, .1f), B(Rests, "herramienta", -.6f, .1f, 1, 2), B(Rests, "pila-mineral", -.9f, -.6f, looks: new[] { 0, 3, 4 }), B(Lamp, "Lámpara de mina", -.6f, .2f, low: 40), B(Rests, "caja-herramientas", -.5f, 0, chance: .6f), B(Walks, "minero", -.7f, -.5f, chance: .2f) } },
        // it leaks yet: what was a pool has a lid on it, and somebody is under it
        new Encounter { id = "fuga de frío", from = .25f, wide = (52, 68), high = (13, 17), deep = (6, 8), pool = (.38f, .82f), liquid = Mat.Water, bits = new[] {
            B(Rests, "tanque-frio", -.6f, -.42f), B(Thing, "Barril congelante", -.95f, -.65f, 1, 2), B(Rests, "ingeniero", .4f, .6f, looks: new[] { 1, 2, 6 }, pool: true), Loot(.45f, .55f, 1, 2, .5f, pool: true), Fill(Mat.Snow, -.95f, -.3f, 0, 3), B(Flies, "dron_hielo", -.2f, .5f, 1, 1, .7f), B(Hangs, "cristal-techo", .0f, .8f, 1, 1, looks: new[] { 0, 3 }), Fill(Mat.Ice, 0, 1, -11, 1, true) } },
        // buried on purpose. Not deep enough
        new Encounter { id = "reactor enterrado", from = .4f, wide = (38, 48), high = (12, 14), wall = Mat.Concrete, doors = .35f, bits = new[] {
            B(Rests, "reactor", .1f, .3f), Fill(Mat.Uranium, .02f, .4f, 0, 4), B(Does.Chest, "cofre", .72f, .85f, rare: 1), Loot(.55f, .65f, 1, 2, .6f), B(Rests, "ingeniero", -.7f, -.2f, 1, 2), B(Lamp, "Luz de emergencia", -.98f, -.9f, low: 48), B(Walks, "infectado_blindado|hinchado", -.3f, .7f, 1, 2), B(Rests, "generador|tablero", -.6f, -.3f, chance: .6f) } },
        // nobody has touched it since. A window wide, to fight in: see Obelisk.cs
        new Encounter { id = "obelisco", from = .3f, often = .12f, wide = (108, 120), high = (40, 47), plinth = 11, doors = 1, bits = new[] {
            B(Rests, "obelisco", 0, 0), B(Rests, "tableta", .14f, .15f), B(Rests, "losa", -.8f, -.4f, 1, 2), B(Rests, "ofrenda", -.3f, -.2f), B(Rests, "ofrenda", .25f, .35f), B(Rests, "ingeniero", .45f, .7f, looks: new[] { 4, 6, 7 }), B(Rests, "estela", .6f, .85f), B(Rests, "pilar", -.9f, -.65f), B(Rests, "huesos", -.9f, .9f, 1, 2) } },
        // a shaft with water up to its neck
        new Encounter { id = "pozo inundado", from = .12f, wide = (30, 38), high = (11, 14), deep = (24, 34), pool = (.24f, .76f), liquid = Mat.Water, bits = new[] {
            B(Rests, "ingeniero", .3f, .7f, looks: new[] { 1, 2, 6 }, pool: true), Gun(.4f, .6f, .5f, .7f, true), Loot(.3f, .7f, 1, 2, .5f, pool: true), B(Rests, "cristal-vivo", .2f, .8f, looks: new[] { 0, 6 }, pool: true), B(Flies, "medusa", 0, .4f, chance: .8f), B(Rests, "escalera", -.7f, -.6f, chance: .4f) } },
        new Encounter { id = "jardín", from = .03f, to = .95f, often = 1.3f, wide = (50, 76), high = (16, 21), bits = new[] {
            B(Rests, "seta", -.6f, .6f, 2, 3, looks: new[] { 0, 1, 2 }), B(Rests, "seta", -.9f, .9f, 2, 4, looks: new[] { 3, 4, 5, 6 }), B(Rests, "hongo", -.9f, .9f, 2, 4), Fill(Mat.FungusDust, -.7f, -.2f, 0, 2), B(Hangs, "hilos", -.6f, .6f, 1, 2), B(Walks, "larva", -.8f, .8f, 1, 3), B(Walks, "hinchado|infectado", -.5f, .5f, chance: .6f), B(Rests, "ingeniero", -.7f, .7f, looks: new[] { 4, 6, 7 }, chance: .6f), Loot(-.6f, .6f, 1, 1, .3f, .4f) } },
        new Encounter { id = "fumarola", from = .62f, often = 1.3f, wide = (50, 68), high = (14, 18), deep = (4, 6), pool = (.3f, .66f), liquid = Mat.Lava, bits = new[] {
            B(Rests, "respiradero", -.9f, -.5f, 1, 2), B(Rests, "respiradero", .5f, .9f), B(Rests, "huesos", -.8f, .8f), Loot(.75f, .9f, 1, 2, .5f, .6f), B(Walks, "infectado_ardiente|golem", .4f, .8f, chance: .5f), B(Hangs, "estalactita", -.8f, .8f, 1, 3, looks: new[] { 6, 7, 8 }) } },
        // they broke into it, and that was all
        new Encounter { id = "bolsa de gas", from = .04f, to = .85f, often = 1.2f, wide = (34, 48), high = (10, 14), shut = true, bits = new[] {
            Fill(Mat.Fumes, -1.25f, 1.25f, 0, 160), B(Rests, "ingeniero", -.5f, .5f, 2, 3, looks: new[] { 0, 1, 2, 3, 5 }), Loot(-.3f, .5f, 1, 2, .4f), Gun(.2f, .6f, .4f, .5f), B(Rests, "herramienta", -.5f, .5f, looks: new[] { 0, 1, 2 }), B(Rests, "cartel-mina", -.1f, .1f, looks: new[] { 2 }, chance: .5f) } },
        // a shelf of glass, sodium on it, and water under it
        new Encounter { id = "estante de sodio", from = .2f, to = .95f, often = .9f, wide = (32, 42), high = (12, 14), deep = (3, 4), pool = (.25f, .75f), liquid = Mat.Water, wall = Mat.Tile, doors = .6f, bits = new[] {
            Beam(Mat.Sodium, -1.1f, 1.1f, 62, 6), B(Rests, "consola|taquilla", -.9f, -.65f), B(Rests, "tubo", .6f, .7f, looks: new[] { 3, 4 }, chance: .7f), Loot(.78f, .88f, 1, 2, .5f), B(Lamp, "Panel de techo", -.9f, -.7f, low: 40, chance: .8f), B(Walks, "infectado", -.9f, .9f, 1, 2) } },
        // ---- places that are nothing but harm, or nearly
        new Encounter { id = "charca de ácido", from = .08f, often = 1.2f, wide = (34, 50), high = (10, 14), deep = (3, 5), pool = (.22f, .78f), liquid = Mat.Acid, doors = .95f, bits = new[] {
            B(Hangs, "saco", -.5f, .5f, 1, 3), B(Rests, "huesos", -.9f, .9f), B(Rests, "huevos", .72f, .92f, looks: new[] { 0, 1, 2 }), Loot(.8f, .92f, 1, 1, .3f, .5f), B(Hangs, "estalactita", -.8f, .8f, 1, 3) } },
        new Encounter { id = "grieta de lava", from = .35f, often = 1.2f, wide = (32, 46), high = (12, 16), deep = (14, 20), pool = (.32f, .68f), liquid = Mat.Lava, doors = .95f, bits = new[] {
            B(Rests, "respiradero", -.92f, -.6f), B(Rests, "respiradero", .6f, .92f), B(Hangs, "estalactita", -.7f, .7f, 2, 4), B(Flies, "dron_fuego|deriva", -.3f, .3f, chance: .4f) } },
        new Encounter { id = "polvorín", from = .1f, often = 1.1f, wide = (34, 46), high = (10, 13), wall = Mat.Rusted, doors = .8f, bits = new[] {
            B(Thing, "Barril explosivo", -.8f, .8f, 3, 5), Fill(Mat.Gunpowder, -.6f, .5f, 0, 2), B(Does.Crates, "", .5f, .7f, 2, 4), B(Rests, "generador", -.9f, -.7f), B(Lamp, "Luz de emergencia", -.98f, -.9f, low: 48), B(Walks, "torreta|petardo|infectado", .3f, .8f), Loot(.75f, .9f, 1, 2, .5f) } },
        new Encounter { id = "sala inundada", from = .15f, often = 1, wide = (40, 54), high = (11, 14), deep = (3, 4), pool = (.15f, .85f), liquid = Mat.Water, wall = Mat.Tile, doors = .8f, bits = new[] {
            B(Rests, "generador", .3f, .6f, pool: true), B(Flies, "medusa", -.3f, .3f, chance: .6f), B(Walks, "acaro_chispa", -.95f, -.8f, 1, 2), B(Lamp, "Tubo de techo", -.9f, .9f, 1, 2, low: 40), Loot(.86f, .95f, 1, 2, .4f) } },
        new Encounter { id = "criadero de esporas", from = .08f, often = 1.2f, wide = (40, 58), high = (14, 19), bits = new[] {
            B(Rests, "seta", -.8f, .8f, 3, 5, looks: new[] { 0, 1, 2 }), B(Hangs, "saco-luz", -.7f, .7f, 2, 4), B(Rests, "hongo", -.9f, .9f, 3, 6), Fill(Mat.FungusGas, -.6f, .6f, 2, 26), B(Walks, "hinchado|larva", -.6f, .6f, 1, 2), Loot(-.3f, .3f, 1, 1, .4f) } },
        // walled in, from outside
        new Encounter { id = "la celda", from = .35f, wide = (28, 36), high = (11, 13), wall = Mat.Concrete, shut = true, bits = new[] {
            B(Rests, "ingeniero", -.6f, -.3f, looks: new[] { 4, 6, 7 }), B(Rests, "huesos", -.2f, .8f, 2, 3), B(Walks, "segador|acechador|acechador_velo", .5f, .8f), Loot(-.1f, .2f, 1, 2, .7f), B(Rests, "camilla", .1f, .3f, chance: .6f), B(Rests, "ofrenda", -.8f, -.6f, looks: new[] { 1, 4 }) } },

        // ---- in the caves as they are
        // the roof is waiting for somebody
        new Encounter { id = "techo de agujas", from = .04f, open = true, often = 1.6f, wide = (30, 46), high = (9, 99), bits = new[] {
            B(Hangs, "estalactita", -.9f, .9f, 6, 10), B(Rests, "huesos", -.6f, .6f, 1, 2), B(Rests, "ingeniero", -.4f, .4f, chance: .4f) } },
        new Encounter { id = "respiraderos", from = .3f, open = true, often = 1.5f, wide = (30, 44), high = (8, 99), bits = new[] {
            B(Rests, "respiradero", -.9f, .9f, 3, 4), B(Rests, "huesos", -.5f, .5f, chance: .6f) } },
        new Encounter { id = "paso cerrado", from = .08f, open = true, often = 1.2f, wide = (32, 44), high = (7, 99), bits = new[] {
            B(Thing, "Barricada", -.6f, -.4f), B(Thing, "Barril explosivo", -.2f, .6f, 2, 3), B(Rests, "generador", .6f, .85f), B(Walks, "torreta", .85f, .95f), B(Rests, "cartel-mina", -.95f, -.8f, looks: new[] { 0, 3 }) } },
        // the Company does not take people back
        new Encounter { id = "ejecución", from = .05f, open = true, wide = (34, 46), high = (8, 99), bits = new[] {
            B(Rests, "atado", -.7f, .3f, 2, 4), B(Rests, "bandera", .7f, .85f), B(Thing, "Bolsas de arena", .45f, .65f, chance: .7f), B(Rests, "ingeniero", -.8f, .2f, 0, 2, looks: new[] { 1, 2 }), B(Lamp, "Reflector de obra", .85f, .98f, chance: .8f), B(Rests, "linterna", -.2f, .5f, chance: .5f) } },
        new Encounter { id = "tumbas", from = 0, to = .9f, open = true, often = 1.2f, wide = (32, 48), high = (6, 99), bits = new[] {
            B(Rests, "tumba", -.9f, .9f, 3, 5), B(Rests, "ofrenda", -.5f, .5f, chance: .5f), Loot(-.6f, .6f, 1, 1, .2f, .35f), B(Rests, "herramienta", -.9f, .9f, looks: new[] { 1, 2 }), B(Rests, "ingeniero", .5f, .9f, looks: new[] { 4, 5 }, chance: .4f) } },
        new Encounter { id = "combate", from = .06f, open = true, often = 1.5f, wide = (40, 56), high = (7, 99), bits = new[] {
            B(Walks, "recluta|soldado", -.95f, -.6f, 2, 3), B(Walks, "infectado|sabueso|acaro", .55f, .95f, 2, 4), B(Thing, "Barricada", -.5f, -.35f), B(Rests, "ingeniero", -.3f, .5f, 1, 2), B(Lamp, "Barra luminosa", -.3f, .2f, 1, 2), B(Rests, "mochila", -.9f, -.6f, chance: .5f), Loot(-.3f, .3f, 1, 1, .25f, .4f) } },
        new Encounter { id = "osario", from = .3f, open = true, wide = (36, 50), high = (8, 99), bits = new[] {
            B(Rests, "osamenta", -.6f, -.2f), B(Rests, "osamenta", .3f, .7f, chance: .8f), B(Rests, "huesos", -.9f, .9f, 2, 4), B(Walks, "acechador", -.3f, .5f, chance: .7f), B(Rests, "muda", -.6f, .8f, chance: .5f), Loot(-.2f, .2f, 1, 1, .4f, .4f) } },
        // they had stopped for the night
        new Encounter { id = "campamento muerto", from = .03f, to = .85f, open = true, often = 1.2f, wide = (34, 46), high = (7, 99), bits = new[] {
            B(Rests, "carpa", -.75f, -.45f), B(Rests, "ingeniero", -.3f, .6f, 1, 3), B(Rests, "mochila", -.4f, .6f, 1, 2), B(Lamp, "Farol portátil", -.2f, .3f, chance: .7f), B(Rests, "botin", .4f, .75f, chance: .6f), Loot(0, .6f, 1, 2, .2f, .7f), B(Rests, "basura", -.8f, .8f, 1, 2), B(Walks, "infectado", .5f, .9f, chance: .5f) } },
        new Encounter { id = "chatarreros", from = 0, to = .7f, open = true, often = 1.2f, wide = (34, 48), high = (7, 99), bits = new[] {
            B(Rests, "tobera|chatarra", -.5f, -.1f), B(Rests, "chatarra", .1f, .6f), B(Rests, "resto", -.8f, .8f, 1, 3), B(Walks, "carronero", -.7f, .7f, 1, 2), B(Walks, "saqueador", -.7f, .7f, chance: .6f), B(Rests, "botin", .6f, .8f), B(Does.Crates, "", -.8f, -.6f, 1, 2), B(Rests, "fogata", -.2f, .1f, looks: new[] { 1 }), Loot(-.4f, .4f, 1, 1, .3f, .6f) } },
        new Encounter { id = "puesta", from = .15f, open = true, often = 1.2f, wide = (28, 40), high = (6, 99), bits = new[] {
            B(Rests, "huevos", -.8f, .8f, 3, 4, looks: new[] { 1, 2, 3 }), B(Rests, "capullo", -.6f, .6f, looks: new[] { 3, 4 }), B(Hangs, "saco|tela", -.6f, .6f, 1, 2), B(Walks, "acaro|acaro|acaro_acido", -.9f, .9f, 1, 2), B(Hangs, "saco-luz", -.4f, .4f, chance: .6f), Loot(-.3f, .3f, 1, 1, .4f, .6f) } },
        // somebody came down to look, and left what he measured with
        new Encounter { id = "medición", from = .4f, open = true, often = .8f, wide = (28, 40), high = (7, 99), bits = new[] {
            B(Rests, "sensor", -.6f, -.3f), B(Rests, "sensor", .3f, .6f, chance: .7f), B(Rests, "mesa", -.1f, .1f), B(Rests, "estela", .7f, .85f), B(Lamp, "Barra luminosa", -.2f, .3f), B(Rests, "ingeniero", .1f, .5f, looks: new[] { 0, 5 }, chance: .6f), Loot(-.1f, .2f, 1, 1, .5f, .5f), B(Flies, "deriva|vigia", -.5f, .5f, chance: .6f) } },
    };
    public static Encounter Meets(string id) => Array.Find(Encounters, e => e.id == id);

    // ---- those with ground of their own: once each, nearly all of them, and then more by how often they are, while there is room
    public const int NearX = 20, NearY = 12;                         // from any of them to whatever else is built, in points
    void Places()
    {
        var own = new List<Encounter>(); foreach (var e in Encounters) if (!e.open) own.Add(e); for (int k = own.Count - 1; k > 0; k--) { int j = dice.Of(0, k + 1); (own[k], own[j]) = (own[j], own[k]); } { int k = own.FindIndex(e => e.plinth > 0); (own[0], own[k]) = (own[k], own[0]); }      // (the largest first, while there is room)
        int want = dice.Of(36, 44); for (int n = 0, put = 0; put < want && n < want * 2; n++)
        {
            var e = n < own.Count ? own[n] : Often(own); int w = (int)(e.wide.hi / 2) + 13, h = (int)((e.high.hi + e.deep.hi) / 2) + 6; (int x, int y) best = default; float most = float.MinValue;
            for (int t = 0, fit = 0; t < 500 && fit < 12; t++)
            {
                int x = dice.Of(Edge + w + 4, W - Edge - w - 4), y = (int)(Surface * (1 - dice.Of(Math.Max(.03f, e.from), e.to))); if (y < Edge + h + 6 || !Clear(x - w, y - h, x + w, y + h, NearX, NearY)) continue; bool under = true; for (int k = -w; k <= w; k += 8) if (y + h > top[x + k] - 10) under = false; if (!under) continue; fit++;
                int open = 0, all = 0; for (int v = -h; v <= h; v += 3) for (int u = -w; u <= w; u += 3) { all++; if (at[(y + v) * W + x + u] == 0) open++; } float score = -Math.Abs(open / (float)all - .15f) + dice.Of(0f, .12f); foreach (var s in sites) if (s.kind == e.id) score -= Math.Max(0, 1 - (Math.Abs((s.x0 + s.x1) / 2 - x) + 2 * Math.Abs((s.y0 + s.y1) / 2 - y)) / 500f); if (score > most) (most, best) = (score, (x, y));
            }
            if (most > float.MinValue) { Chamber(e, best.x, best.y); put++; }
        }
    }
    Encounter Often(List<Encounter> of) { float all = 0; foreach (var e in of) all += e.often; float at_ = dice.Of(0f, all); foreach (var e in of) if ((at_ -= e.often) < 0) return e; return of[^1]; }
    void Chamber(Encounter e, int cx, int cy)
    {
        var s = New(e.id, e.wall != 0 ? 3.4f : 3); s.meets = e; s.wall = e.wall; s.liquid = e.liquid; float w = dice.Of(e.wide.lo, e.wide.hi), h = dice.Of(e.high.lo, e.high.hi), d = e.liquid == 0 ? 0 : dice.Of(e.deep.lo, e.deep.hi); int f = cy - (int)((h - d) / 2), x0 = cx - (int)(w / 2), x1 = x0 + (int)w; bool built = e.wall != 0, turned = dice.Chance(.5f); s.side = turned ? -1 : 1;
        // the hollow: a room, or a cave with its floor nearly even
        if (built) { s.parts.Add((x0, f, x1, f + (int)h)); Hollow(s, Box(x0, f, x1, f + (int)h), 0); }
        else { float peak = dice.Of(-.25f, .25f) * w; Hollow(s, (x, y) => { float t = Math.Abs(x - cx) / (w / 2), tall = h * (.76f + .32f * MathF.Exp(-(x - cx - peak) * (x - cx - peak) / (w * w * .07f))), roof = tall * MathF.Pow(Math.Max(0, 1 - t), .36f), low = f - .5f + (Perlin(x, f + .5f, 19, 19, seed * 31 + 45) - .5f) * 2.4f; float up = y - f - roof; if (y > f && y - f < tall) up = Math.Min(up, (t - 1 + MathF.Pow((y - f) / tall, 1 / .36f)) * w / 2); return Math.Max(low - y, up); }, .32f); }      // (at its ends the wall is nearer aside than over it)
        if (d > 0)
        {
            var (a, b) = turned ? (1 - e.pool.hi, 1 - e.pool.lo) : e.pool; s.pool0 = x0 + w * a; s.pool1 = x0 + w * b; float mid = (s.pool0 + s.pool1) / 2, half = (s.pool1 - s.pool0) / 2, steep = d > 12 ? 9 : 3; s.full = f - 1.3f;
            Hollow(s, (x, y) => Math.Max(y - f - 1, built ? Math.Max(Math.Abs(x - mid) - half, f - d - y) : Math.Max(Math.Abs(x - mid) - half, f - .5f - d * MathF.Pow(Math.Max(0, 1 - MathF.Pow(Math.Abs(x - mid) / half, steep)), .7f) - y)), built ? 0 : .25f);
            if (e.islet > 0) s.stuff.Add(((x, y) => Math.Max(Math.Abs(x - mid) - e.islet / 2 - Math.Max(0, f - y) * .32f, y - f - .3f), 0));
        }
        if (e.plinth > 0) { float mid = (x0 + x1) / 2f, half = e.plinth; s.stuff.Add(((x, y) => Math.Min(Math.Max(Math.Abs(x - mid) - half, y - f - .4f), Math.Max(Math.Abs(x - mid) - half - 4, y - f + .6f)) + (y < f - 2.6f ? 9 : 0) - Worn(x, y) * .2f, Core.Mat.Sill)); }      // (cut straight: the wear that is added to all of them is taken from it)
        foreach (int side in new[] { -1, 1 })
        {
            if (e.shut ? side != s.side : side != -s.side && !dice.Chance(e.doors)) continue; float ex = side < 0 ? x0 : x1;
            if (built) { float to = ex + side * 7; Hollow(s, Box(Math.Min(ex, to), f, Math.Max(ex, to), f + 6), 0); s.doors.Add(((int)to, f + 3)); s.outs.Add((side, 0)); } else { ex += side * 4; Hollow(s, Tube(cx + side * w * .36f, f + 3.2f, ex, f + 3.2f, 3.6f), .3f); Door(s, ex, f + 3.2f, side, 0); }
            // (what shuts it: earth, that any shot digs)
            if (e.shut) { float px = ex + side * (built ? 2.6f : 2.2f); s.stuff.Add(((x, y) => Math.Max(Math.Abs(x - px) - 2.1f, Math.Abs(y - f - 3) - 6), Core.Mat.Dirt)); plugs.Add((sites.Count, int.MinValue)); }
        }
        if (e.vein != 0) { float vx = s.side > 0 ? x1 - 1 : x0 + 1, vy = f + 3.4f; s.stuff.Add(((x, y) => MathF.Sqrt((x - vx) * (x - vx) / 2.2f + (y - vy) * (y - vy)) - 1.25f, e.vein)); s.stuff.Add(((x, y) => MathF.Sqrt((x - vx) * (x - vx) / 2 + (y - vy) * (y - vy)) - 4.4f, Core.Mat.Granite)); }
        (s.a, s.b, s.mid) = (x0 + 1, x1 - 1, f); s.floor = _ => f; s.says = (int)w * Point + " de ancho"; Cut(s, x0 - 14, (int)(f - d) - 10, x1 + 14, f + (int)(h * 1.12f) + 10, built ? Is.Wall : Is.Rock, built ? 1.3f : 0);
    }

    // ---- those in the caves there are: where the floor is even enough and he gets to, away from all else
    public readonly List<(int x, int y, int kind, int wide, int seed)> meets = new List<(int, int, int, int, int)>(); public const int MeetsNear = 58;
    void Meet()
    {
        var reach = Reach(start, out _); var all = new List<(int x, int y)>(); for (int y = Edge + 3; y < Surface; y++) for (int x = Edge + 6; x < W - Edge - 6; x += 2) { int i = y * W + x; if (at[i] == 0 && at[i - W] != 0 && !float.IsInfinity(reach[i]) && y < top[x] - 14) all.Add((x, y)); }
        var own = new List<Encounter>(); foreach (var e in Encounters) if (e.open) own.Add(e); int want = dice.Of(28, 36);
        for (int n = 0; n < 400 && meets.Count < want && all.Count > 0; n++)
        {
            var e = meets.Count < own.Count && n < 200 ? own[(n + (seed & 7)) % own.Count] : Often(own); int kind = Array.IndexOf(Encounters, e); if (meets.Count < own.Count && n < 200 && meets.Exists(m => m.kind == kind)) continue; int half = (int)(dice.Of(e.wide.lo, e.wide.hi) / 2); (int x, int y) best = default; float most = -1;
            for (int t = 0; t < 60; t++)
            {
                var (x, y) = all[dice.Of(0, all.Count)]; float deep = 1 - y / (float)Surface, near = 999; if (deep < e.from || deep > e.to || Math.Abs(x - start.x) + Math.Abs(y - start.y) < Calm) continue; foreach (var m in meets) near = Math.Min(near, MathF.Sqrt((x - m.x) * (x - m.x) + 2 * (y - m.y) * (y - m.y)) - (m.kind == kind ? 120 : 0)); if (near < MeetsNear || near <= most || altars.Exists(a => Math.Abs(a.x - x) < half + 8 && Math.Abs(a.y - y) < 16) || sites.Exists(s => x + half > s.x0 - 5 && x - half < s.x1 + 5 && y > s.y0 - 14 && y < s.y1 + 8)) continue;
                if (Even(x, y, half, (int)e.high.lo)) (most, best) = (near, (x, y));
            }
            if (most > 0) meets.Add((best.x, best.y, kind, half * 2, dice.Of(1, 1 << 24)));
        }
    }
    // whether the floor goes on so far to both sides, near as high, with that much over it
    bool Even(int x, int y, int half, int high)
    {
        foreach (int side in new[] { -1, 1 }) for (int k = 1, f = y; k <= half; k++) { int X = x + side * k; if (X < Edge + 3 || X > W - Edge - 4) return false; int was = f; while (f > was - 3 && at[(f - 1) * W + X] == 0) f--; while (f < was + 3 && at[f * W + X] != 0) f++; if (at[f * W + X] != 0 || at[(f - 1) * W + X] == 0 || Math.Abs(f - y) > 4) return false; for (int v = 1; v < high - 1; v++) if (at[(f + v) * W + X] != 0) return false; } return true;
    }
}

public partial class App
{
    const int Meets_ = 4000;
    sealed partial class Furnisher
    {
        // what the row says, bit by bit
        public void Meeting(Map.Encounter e)
        {
            int f = Y(s.mid), x0 = X(s.a), x1 = X(s.b); foreach (var b in e.bits)
            {
                if (!Yes(b.chance)) continue; float lo = b.from, hi = b.to; int l, r; if (b.pool) (l, r) = (X(s.pool0), X(s.pool1)); else { if (s.side < 0) (lo, hi) = (-hi, -lo); (lo, hi) = ((lo + 1) / 2, (hi + 1) / 2); (l, r) = (x0, x1); } int At(float t) => l + (int)((r - l) * t);
                if (b.does == Map.Does.Fill) { int from = b.pool ? (int)((s.full + .5f) * P) - cy : f; Matter(b.mat, At(lo), At(hi), from + b.low, from + b.high, b.pool, e.liquid); continue; } if (b.does == Map.Does.Beam) { Shelf(b.mat, At(lo), At(hi), f + b.low, b.high); continue; }
                int many = I(b.least, b.most); for (int k = 0; k < many; k++)
                {
                    // (each in a part of its own of the stretch they share)
                    int x = At(lo + (hi - lo) * (k + F(.1f, .9f)) / many), y = b.pool ? f + 10 : e.open ? Over(x, f) : f + 22, n = b.looks == null ? -1 : Any(b.looks); string of = Any(b.of); if (Stands(x, y) && !b.pool) y = Floor(x, y) + 12;
                    switch (b.does)
                    {
                        case Map.Does.Rests: Set(of, n, x, y, b.faces ? s.side < 0 : null); break; case Map.Does.Hangs: Hang(of, n, x, y + b.low); break; case Map.Does.Lamp: Lamp(of, x, y + b.low); break; case Map.Does.Thing: Thing(Prop.Any(of), x, y); break;
                        case Map.Does.Walks: Who(of, x, y); break; case Map.Does.Flies: Who(of, x, Math.Min(Floor(x, y) + 60, Roof(x, y) - 30), true); break; case Map.Does.Arm: Arm(x, y, Yes(b.rare)); break; case Map.Does.Parts: Parts(x, y, 1, b.rare); break; case Map.Does.Crates: Crates(x, y, many); k = many; break;
                        case Map.Does.Chest: if (Set(of, n, x, y) is Deco o) { if (Yes(.5f)) o.holds = Piece(b.rare); else Holds(o, true, .5f); } break;
                    }
                }
            }
        }
        int Over(int x, int f) { for (int up = 10; up < 60; up += 4) if (!Stands(x, f + up)) return f + up; return f + 30; }
        // matter, in what is free there: gas stays as long as nobody lets it out
        void Matter(Mat m, int l, int r, int low, int high, bool pool, Mat over)
        {
            var g = a.grid; bool gas = Core.Material.All[(int)m].kind == Kind.Gas; for (int x = Math.Max(0, l); x <= r && x < W; x++)
            {
                // (from the ground up, and in what is hollow there and no further)
                int y = Math.Max(0, low); if (!pool) while (y < low + 24 && Stands(x, y)) y++; for (int top = y + high - low; y < top && y < H; y++) { int i = y * W + x; if (g.mat[i] != 0 && !(pool && g.mat[i] == (byte)over)) if (pool) continue; else break; g.Set(x, y, m); if (gas) g.calm[i] = true; }
            }
        }
        // a floor of boards from one wall to the other (of glass, under what must not get wet), and on it, up to the roof or so thick, what is loose
        void Shelf(Mat m, int l, int r, int low, int thick)
        {
            var g = a.grid; var board = m == Mat.Sodium ? Mat.Glass : Mat.Wood; int cut = I(0, 9); for (int x = Math.Max(0, l); x <= r && x < W; x++) { bool ends = false; for (int v = 0; v < thick + 5 && low + v < H; v++) { int i = (low + v) * W + x; if (g.mat[i] != 0) { if (v > 4) ends = true; if (ends) break; continue; } if (v < 5) g.Set(x, low + v, board); else if (v < thick + 1 + (int)(4 * Skin.Hash(x / 5, cut, 7))) g.Set(x, low + v, m == Mat.Gravel && Yes(.3f) ? Mat.Soil : m); } }
        }
    }
}
