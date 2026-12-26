using System.Collections.Generic;
using Core;
using Engine;

/// The pixel-art icon of every projectile and module, 16x16 and in its own colours.
public static class Icons
{
    const int Side = 16;

    // One letter, one colour, shared by every drawing; '.' is clear
    static readonly Dictionary<char, uint> Palette = new Dictionary<char, uint>
    {
        ['k'] = 0x14111c, ['w'] = 0xffffff, ['v'] = 0xc9d2e0, ['g'] = 0x8a93a8, ['d'] = 0x4c5268, ['r'] = 0xee3a45, ['R'] = 0x8f1730, ['p'] = 0xffa3ae,
        ['o'] = 0xff8a2a, ['O'] = 0xc04a18, ['y'] = 0xffd23f, ['Y'] = 0xfff3a8, ['u'] = 0xb07d24, ['e'] = 0x4fd35a, ['E'] = 0x1f7a3a, ['l'] = 0xc2f53c,
        ['L'] = 0x6aa81e, ['c'] = 0x4fe0f0, ['C'] = 0xc4fcff, ['t'] = 0x1b87ab, ['b'] = 0x3f8cff, ['B'] = 0x2349b0, ['i'] = 0x9cc8ff, ['m'] = 0xa45cff,
        ['M'] = 0x5c2ba8, ['q'] = 0xdcb4ff, ['a'] = 0xff4fb0, ['A'] = 0xa01c70, ['n'] = 0xb0763c, ['N'] = 0x6a4222, ['s'] = 0xecc878, ['z'] = 0x05030a,
    };

    // Rows from the top, joined with '/'. Trigger versions are not here: they borrow the drawing of their Base
    static readonly Dictionary<Part, string> Drawings = new Dictionary<Part, string>
    {
        // Projectile
        [Projectile.Bolt] = "................/................/................/................/................/..k....kk......./.kRkkkkrrkk...../.kkkRrrroookk.../kRkRrroooyyYykk./.kRrroooyYYwwwYk/kRkRrroooyyYykk./.kkkRrrroookk.../.kRkkkkrrkk...../..k....kk......./................/................",
        [Projectile.Ball] = "kk.......kkkk.../ook.....kYyyyk../ook....kYYYyyok./kk....kYYwYYyyok/......kyYYYyyyok/..kk..kyyYyyyook/.kyyk.kyyyyyyook/.kyyk..koyyoook./..kk....kooook../.......kkkkkk.../....kkkyyk....../...kookyyk....../...kookkk......./.kkkkkkkkkk...../kggggggggggk..../.kkkkkkkkkk.....",
        [Projectile.Sphere] = ".........kk...../..k.....kcck..../.kck..kkkkcckk../kcck.kttttkkkCk./kck.ktcccctk.k../.k.ktcCCCCctk.../..ktcCCwwCCctk../..ktcCwwwwCctk../.kktcCwwwwCctk../kCktcCCwwCCctkk./.k.ktcCCCCctkkck/....ktcccctkkcck/..kk.kttttk.kck./.kcckkkkkk...k../..kccck........./...kkk..........",
        [Projectile.Orb] = ".....kkkkkk...../...kkiiibbbkk.../..kiikkkkkkbbk../.kbik.kkkk.kiik./.kbk.kiibbk.kik./kbk.kiiiibbk.kik/kbkkiiwiibbBkkik/kbkkiiiibbbBkkik/kikkbiibbbbBkkbk/kikkbbbbbbBBkkbk/kik.kbbbbBBk.kbk/.kik.kBBBBk.kbk./.kiik.kkkk.kibk./..kbbkkkkkkiik../...kkbbbiiikk.../.....kkkkkk.....",
        [Projectile.Heavy] = "................/................/k.kk.kkkkkkk..../RkRRkRRRRRRRkk../k.kkkrvrpppprRk./kkRkkrvrrrrrrprk/RRRRkrvrrrrrrwpr/kkkkkrvrrrrrrrpr/kRRRkrvrrrrrrrrr/Rkkkkrgrrrrrrrrr/kkRRkRgRrrrrrrrk/kkkkkRdRRRRRRRk./RRkRkRRRRRRRkk../kk.k.kkkkkkk..../................/................",
        [Projectile.Saw] = "........kk....../...kkkkkvvk...../..kvvvvkvvvkkk../..kvvvvvvvvkvvk./..kkvvvggggvvvk./.kvvvgggggggvvk./kvvvvgddddggvvk./kvvvggdkkdgggkk./.kkvggdkkdgggvvk/.kvvggddddggvvvk/.kvvggggggggvvk./.kvvvggggggvkk../.kvvkvvggvvvvk../..kkkvvvkvvvvk../.....kvvkkkkk.../......kk........",
        [Projectile.Pellets] = "..........kkk.../.........kYYsk../........kYwYYsk./.....kkksYYYYsk./....kuusksYYsuk./...kukkk.kssukk./....k.....kkYYsk/....kkkkkkkYwYYs/...kuuussssYYYYs/....kkkkkkksYYsu/....k.....kkssuk/...kukkk.kYYskk./....kuuskYwYYsk./.....kkksYYYYsk./........ksYYsuk./.........kssuk..",
        [Projectile.Digger] = "....kkkkkk....../..kkYYyyyykk..../.kYyyyyyyyyuk.../kYyukkkknnyyuk../kyuk...knnnyyuk./kyk...knnNkyyuk./.k...knnNk.kyyuk/....knnNk..kyyuk/...knnNk....kyuk/..knnNk.k..kkyyk/.knnNkkkykkYkkyk/.knNkkykkykdykk./..kkkgggvkdggvk./.kggvggggdggggvk/kdgggdggggggdggk/.kkkkkkkkkkkkkk.",
        [Projectile.Blaster] = "..........kggggg/..........kggggg/.........kkoodvg/.......kkoooygdg/.....kkoooyyOydg/...kkooyyyyyYYgg/.kkoyyyYYYOYYYgg/kyYYYwwwwwwwwOgg/kyYYYwwwwwwOwwgg/.kkoyyyYYOYYYYgg/...kkooyyyyyOYvg/.....kkoooyyyydg/.......kkoooygdg/.........kkooggg/..........kggdgg/..........kgdggg",
        [Projectile.Drill] = "wYok............/ywYok.........../oywYok........../koywYok......k../.koywYok....kyk./..koywYok..k.kkk/...koywYokkYkdyg/....koywYokkkggg/.....koywYYkkggg/......koywwwgggg/.......kYwwwYdvg/......k.kwwwggdg/....kkYkkdYgvgdg/...kykgggggggggg/....kkggdgvggdgg/.....kggdgggdggg",
        [Projectile.Fire] = ".k..k.........../krkkrkk..k....../.krkkrrkkrk...../krkrrkrookk...../.krrorroorrkk.../krkroooroooork../.krroyyooyyoork./krkroyyyyyyyork./.krrooyYYYYyyork/..kroyyYwwwYyork/.krkoyYwwwwYyork/..kkroyYwwwYyork/....kroyYYYyork./.....krooooork../......kkrrrkk.../........kkk.....",
        [Projectile.Rocket] = "...........kkk../.........kkrrrk./........krrrrrk./.......kvvrrrrk./......kvwvvrrrk./..kk.kvwvvvgrk../.krrkvwvccvgk.../krrrvwvvccggk.../krRvwvvvvggk..../.kRvvvvvggRk..../..kovvvggrRk..../.koYoggRrrRk..../koYyokkRrrk...../kyyok..kRk....../kook....k......./.kk.............",
        [Projectile.Dynamite] = "..........kwk.../.......kkkwYwk../......knnkkwk.../.....knkknkk..../...kknkk.kk...../..krrkrrkrrk..../.kprrprrprrRk.../.kprRprRprRRk.../.kyyyyyyyyyuk.../.kuuuuuuuuuuk.../.kprRprRprRRk.../.kprRprRprRRk.../.kprRprRprRRk.../.krrRrrRrrRRk.../..kRRkRRkRRk..../...kk.kk.kk.....",
        [Projectile.Bomb] = "............kkk./.........kkknnyk/........kgvnkywy/......kkkdgk.kyk/....kkddkkk...k./...kgggdddk...../..kgggggddBk..../.kggwgggdddBk.../.kggggggdddBk.../.kdggggdddBBk.../.kddddddddBBk.../.kdddddddBBBk.../..kdddddBBBk..../...kBBBBBBk...../....kkBBkk....../......kk........",
        [Projectile.Acid] = "...kk......k..../..kllk....klk.../..kllkkkkk.k..../...kkkllllkk.k../...kllllllllkLk./..kllYYlllllLk../.kllYwYllLlllLk./.kllYYllLYLllLk./.klllllllLlllLk./.kllLllllllllLk./.klLYLllllllLLk./..klLllllllLLk../..klLLllLLLLk.../..klkklLkklLk.../..kLkklk..kLk.../...k.kLk...k....",
        [Projectile.Ice] = ".......kk......./.....kkCCkk...../...kkCCwCcckk.../..kCCwwCccccck../.kCwwwwCccccttk./.kCCwwCiicccctk./.kCwCCiiiiccctk./.kCwwCiiiitcctk./.kCwwCiiiittctk./.kCwwCiiiittctk./.kCCwciiiittctk./.kccccttttccttk./..kccccctttttk../...kkccctttkk.../.....kkttkk...../.......kk.......",
        [Projectile.Lightning] = ".......kkkkk..../......kiwwwik.../.....kiwwwik..../....kiwwwik...../...kiwwwik....../..kiwwwikkk...../.kiwwwwwwwik..../.kbbbiwwwwik..../..kkkiwwwik...../...kiwwwik....../...kiwwik......./..kiwwik......../..kiwik........./.kiwik........../.kibk.........../..kk............",
        [Projectile.Void] = "................/................/......kkkk.kkk../....kkMMMMkmmmkk/...kMMzzzzMMmmmm/...kMzzzzzzMkkqm/..kMzzzzzzzzMqmk/..kMzzzzzzzzqqk./.kmMzzzzzzmqmk../kmmMzzzzmqqmMk../mmkkMzqqqmzMk.../mqqqqqqmzzMMk.../kkmmmkMMMMkk..../..kkk.kkkk....../................/................",
        // Static
        [Projectile.Explosion] = "......krrk....../..kk..krrk..kk../.krrk.kook.krrk./.krrrkkookkrrrk./..krooryyroork../...koyoyyoyok.../kkkkrowwwworkkkk/rrooyywwwwyyoorr/rrooyywwwwyyoorr/kkkkrowwwworkkkk/...koyoyyoyok.../..krooryyroork../.krrrkkookkrrrk./.krrk.kook.krrk./..kk..krrk..kk../......krrk......",
        [Projectile.Blaze] = "......krk......./......kork....../..k..koyork.k.../.krk.koYYokkrk../.kork.kook.kork./koyork.kk.koyork/koYYok.kk.koYYok/.kook.kook.kook./..kk..kook..kk../.krk...kk..krk../.kork..k...kork./koyorkkrk.koyork/koYYokkorkkoYYok/.kookkoyorkkook./..kk.koYYok.kk../......kook......",
        [Projectile.FreezeField] = "................/......kkkk....../....kkCCcckk..../...kCCkkkkcck.../..kCkk.k..kkck../.kCk.kkwkk..kck./kcckkwkwkwk.kcck/kck.kkiwikk..kck/kckkwwwwwwwk.kck/kck.kkiwikk..kck/kck.kwkwkwk..kck/kck..kkwkk...kck/kcckkkkkkkkkkcck/tttttttttttttttt/kiiiiiiiiiiiiiik/.kkkkkkkkkkkkkk.",
        [Projectile.SparkField] = "....kkkkkkkk..../...kiiiiiibbk.../..kiikkkkkkbbk../.kikk...kwkkkbk./kiiwwk.kwkwkkbbk/kwwkkwkkwkwkkwwk/kik.kwkwk.kwwkbk/kik..kwk.k.kkkbk/kikkk.k.kck..kbk/kikcck.kckckkkck/kcckkckkckckccbk/kbbkkckck.kckbbk/.kbkkkck...kkbk./..kbbkkkkkkbbk../...kbbbbbbbbk.../....kkkkkkkk....",
        [Projectile.DustVacuum] = ".kk.kYsk.....kk./kYskksuk....kYsk/ksukggk.....ksuk/.kkggk.kkk...kk./.kgggkkvvvkk..kk/kkggkkvvvvggkkYs/Ysgkkvvkkkggkksu/sugkkvvYskkggkkk/kkggkvvsukYsgk../.kggkkvvvksugk../.kgggkkkkkggk.../.kkgggkkkgggkkk./kYskgggggggkkYsk/ksukkkkkkkkkksuk/.kk.kYsk.kYskkk./....ksuk.ksuk...",
        [Projectile.LiquidVacuum] = ".kkk........kkk./kkikkk.....kkikk/kkbkttk....kkbkk/kiwbkk.kkkkkiwbk/kbbbkkkccckkbbbk/kkBkkkccccttkBkk/.ktkkcckkkttkkk./.ktkkcckk.kttk../.kttkcccckkttk../.kttkkccckkttk../.kkttkkkkktkkkk./kkikttkkktttkikk/kkbktttttttkkbkk/kiwbkkkkkkkkiwbk/kbbbkk....kkbbbk/kkBkk......kkBkk",
        [Projectile.Cloud] = "......kkkk....../.....kwwwwk...../..kkkwwvvvvkk.../.kwwwwvvvvvggk../kwwvvvvvvvvvvgk./kwvvvvvvvvvvvggk/kvvvvvvvvvvvgggk/kgvvgggvvgggggdk/.kgggggggggdddk./..kkkkkkkkkkkk../.kbk.kikkbk.kik./kibkkbkkibkkbk../kbkkibkkbkkibk../.kkkbkk.kkkbkk../.kikkkbkkikkkbk./kbk.kbkkbk.kbk..",
        // Matter
        [Projectile.WaterJet] = "......kbk......./.....kibk......./.....kibbk....../....kiibbk....../....kibbbbk...../...kiibbbbk...../...kibbbbbbk..../..kiibbbbbbbk.../..kiwbbbbbbBk.../..kiwbbbbbbBk.../..kiwibbbbbBk.../..kbbwbbbbBBk.../...kbbbbbBBk..../....kBBBBBk...../.....kkkkk....../................",
        [Projectile.OilJet] = "..kkkkkkkkk...../.kgvvvvvvvgk..../.kdgggggggdk..../.krrrrrrrrRk..../.kprrrrrrrRk..../.kdddddddddkkk../.kprkkkrrrRvvvk./.kprkkkrrrRggvk./.kprrkrrrrRkkgk./.kdddddddddk.k../.kprrrrrrrRkknk./.kprrrrrrrRknNk./.krrrrrrrrRknNNk/.kgvvvvvvvgksNNk/.kdddddddddkNNNk/..kkkkkkkkk.kNk.",
        [Projectile.AcidJet] = ".....klkklk...../.....kkkklk...../....kvvvvvvk..../.....kvkkvk...../.....kvklvk...../.....kvkkvk...../....kvkklkvk..../....kvkkkkvk..../...kvklllllvk.../..kvlllYlllLvk../..kvllYwYllLvk../.kvllllYllYlLvk./.kvlYlllllllLvk./.kvlllllLllLLvk./..kvvvvvvvvvvk../...kkkkkkkkkk...",
        [Projectile.CementJet] = ".............kk./............knnk/...........knnNk/..........knnNk./.....k...knnNk../....kgk.kdNkk.../...kvvgkddk...../..kvwvvgdk....../.kvwvvgggk....../kvwvvgggggk...../.kgvgggggddkk.../kvvggvvvggvggk../vvvgvvgvvvvgggk./gggvvvvgggggggdk/kdddddddddddddk./.kkkkkkkkkkkkk..",
        [Projectile.LavaJet] = "...kkk........../..kdddkk......../.kdvggddkk....../kdvgddddook...../kdgdddoYYyok..../kddddoYYYYyok.../kddddooyYYyok.../.kdddddoyYYok.../..kdddkkoyYok.../...kkk.koyYok.../.......koYyokk../....kk.koYyokdk./..kkddkoyYyyoddk/.kdNoyyyYYYyyoNd/kddoyYyyyyyYyodd/.kNddooooooooNdk",
        [Projectile.PowderJet] = ".......k.kyk.k../......kykkYkkyk./.......kYkwkYk../.......kkwwwkk../......kyYwwwYyk./.......kkwwwkk../.......kYkwkYk../.....kkdkkYkkyk./....kdgddkk..k../...kdgddddk...../..kdgddkdddk..../.kddddgdddddk.../.kdkddddddkddk../kdgdddkddgddddk./kdddkdddddddddk./.kkkkkkkkkkkkk..",
        [Projectile.SandHeap] = "........k......./.......kYk....../.......kk......./......kskk....../.......kkYk...../......kYssk...../.....kYsssk...../....kYsYsssk..../...kYsssssusk.../...ksYssusssk.../..kYssssssYsuk../.kYssYsssusssuk./kYsssssYsssssuuk/ksssusssssYssuuk/kuuuuuuuuuuuuuuk/.kkkkkkkkkkkkkk.",
        // Modifier
        [Module.Faster] = "................/.kkk...kkk....../keeek.klllk...../.keeek.klllk..../..keeek.klllk.../...keeek.klllk../....keeek.klllk./.....keeek.klllk/.....kEEEk.keeek/....kEEEk.keeek./...kEEEk.keeek../..kEEEk.keeek.../.kEEEk.keeek..../kEEEk.keeek...../.kkk...kkk....../................",
        [Module.Slower] = ".....kkkkkk...../...kkaaapppkk.../..kaaapwwppaak../.kaaappwwppaaak./kaaaappwwppaaaAk/kaaaappwwppaaaAk/kAkAAkppkAAkAAAk/kvkkvkkvkkvkkvk./.kvkkvkvkvkkvk../..kvkvkvkvkvk.../...kvkvvvkvk..../....kvvvvvk...../.....koook....../.....koyok....../......kok......./.......k........",
        [Module.Homing] = ".......kkrrkk.../......krrrrrrk../.....krrkkkkrrk./....krrkkwwkkrrk/kk..krkkwrrwkkrk/EEk.krkkwrrwkkrk/EEk.krkkwrrwkkrk/eEk.krrkkwwkkrrk/eek..krrkkkkrrk./eek...krrrlrrk../eeek...kklllk.../keeekk.klllllk../.keeeekkkeekk.../..keeeeeeeek..../...kkeeeeek...../.....kkkkk......",
        [Module.Magnet] = ".k...........k../kykkk.....kkkyk./.kkvvk...kvvkk../kykvvk...kvvkyk./.kkvgk...kvgkk../..krRk...krRk.../.kprRk...krrRk../.kprRk...krrRk../.kprRk...krrRk../.kprrRkkkRrrRk../.krprrRRRrrrRk../..krprrrrrrRk.../...krrrrrrRk..../....kRRRRRk...../.....kkkkk....../................",
        [Module.Pierce] = "......kkkk....../.....kmmmmk...../.....kmqqMk...../.....kmqmMkk..../.....kmqmMkyk.../.....kmqmMkyyk../.kkkkkmkkkkyyyk./kYYYYYYkkYYYYyyk/kyyyyyykkyyyyyok/.kkkkkmkkkkyyok./.....kmqmMkyok../.....kmqmMkok.../.....kmqmMkk..../.....kmmmMk...../.....kMMMMk...../......kkkk......",
        [Module.Bounce] = "........kllllllk/.........klllllk/.k........kllllk/kEk......klllllk/kEEk....klllkllk/keEEk..klllk.klk/.keEEkklllk...k./..keeElllk....../...keellk......./....keek......../..k..kk..k....../.kykkYk.kyk...../.kkkkkkkkkkkkkk./kvvvvvvvvvvvvvvk/kddddddddddddddk/.kkkkkkkkkkkkkk.",
        [Module.Harder] = "............kkk./...........kvwwk/..........kvwwvk/.........kvwwgk./........kvwwgk../.......kvwwgk.../......kvwwgk..../.k...kvwwgk...../kyk.kvwwgk....../kyykvwwgk......./.kyywwgk......../..kyygk........./.knnyyyk......../knnNkkyyk......./krNk..kk......../.kk.............",
        [Module.Heavy] = ".....kvvvvk...../....kvvkkvgk..../....kvk..kgk..../....kvgkkggk..../....kkvgggkk..../...kvvvvvvvgk.../...kvwggggdgk.../..kvwggggggdgk../..kvwggggggdgk../.kvwgggggggddgk./.kvwgggggggddgk./kvwggggggggdddgk/kvwggggggggdddgk/kvgggggggggdddgk/kddddddddddddddk/.kkkkkkkkkkkkkk.",
        [Module.Quick] = "................/.....kkkkkk...../...kkcccccck..../..kccccccccck.../..kcckkkkkkck.../.kcck.....kkkkk./.kcck....kccccck/..kbk.....kccck./.kbbbk.....kck../kbbbbbk....kbbk./.kkkkk.....kbbk./...kbkkkkkkbbk../...kbbbbbbbbbk../....kbbbbbbkk.../.....kkkkkk...../................",
        [Module.Focus] = "................/kk............../yykk............/NNyykk........../NNNNyykk......../NNNNNNyykk..kkk./NNNNNNNuyykkrrrk/YYNYYNYYuYYrwwwr/ooNooNoouoorwwwr/NNNNNNNuyykkrrrk/NNNNNNyykk..kkk./NNNNyykk......../NNyykk........../yykk............/kk............../................",
        [Module.Longer] = "..kkkkkkkkkkk.../.knnnnnnnnnnnk../.kNNNNNNNNNNNk../..kvkkkkkkkvk.../..kvsssssssvk.../..kvYssssssvk.../...kvYsssgvk..../....kvYsvkk...../.....ksvk......./....kvksvkk...../...kvkkskkvk..../..kvkkYskkkvk.../..kvkYsssskvk.../..kvYssssssvk.../.knnnnnnnnnnnk../.kNNNNNNNNNNNk..",
        [Module.Bursting] = "k....kkkk...k.../dk..kOooOk.kdk../k.kkOooooOkkk.../.kOooyyyoooOk.../kOooyyyyyoooOk../kOooywwwyyooOk../kOOyywwwyyoOOk../.kOOywwwyyOOk.../.kOoyyyyyoOk..../kOOooyyyooOkkk../.kOoooooooOkek../kkOOOOOookkkekkk/dkkkkkkOOkeeeeek/k......kkkkkekkk/...........kek../...........kkk..",
        [Module.Giver] = ".....kkkk......./....kvvvvk....../..kkkggggkkk..../.kvvvvvvvvvvk.../.kvkkkkkkkkgk.../.kvkeeeeeekgk.../.kvkeewweekgk.../.kvkeewweekgk.../.kvkwwwwwwkgk.../.kvkwwwwwwkgk.../.kvkeewweekgk.../.kvkeewweekgk.../.kvkeeeeeekgk.../.kvkkkkkkkkgk.../.kggggggggggk.../..kkkkkkkkkk....",
        [Module.Burning] = ".......k......../..k...krk...k.../.krk..krk..krk../..k...krokkrk.../.krk.krookkrrk../.krrkkroookrork./krrokroyyokroork/kroyrroyyorroyor/koyyooyYYyooyYyo/koYyooyYwYyoyYYy/.kyyyyyYwwyyyyyk/.kkkkkkkkkkkkkk./kyyYYYwwwwwwYwk./.kkkkkkkkkkkkk../................/................",
        [Module.Dripping] = "...........kkk../.kkkkkkkkkkLlLk./kLLLlllllllYYlLk/LllYYYYllllYwYlk/kLlllllllllYYlLk/.kllkllkkllklLk./.kllklLkkllkkk../.klLkklkkYlk..../..klk.kklYllk.../...k...kllLlk.../...k....kLLk..../..klk....kk..k../.klYlk......klk./.kllLk.....klYlk/..kLk......kllLk/...k........kLk.",
        // Multiple
        [Module.Two] = "...........kk.../..........kcck../.........kwCcck./........kcCCcctk/........kccccttk/..kk..kkttccttk./.kvvkkttkkkttk../kvvvvtkk...kk.../kvvvvtkk...kk.../.kvvkkttkkkcck../..kk..kkttwCcck./........kcCCcctk/........kccccttk/.........kccttk./..........kttk../...........kk...",
        [Module.Three] = "........kkkk..../.......kYYeEk.../.......kYweEk.../.......keeeEk.../......kEEEEEk.../..kk.kEkkkkkkkk./.kvvkEk...kYYeEk/kvvvvkkkkkkYweEk/kvvvvEEEEEEeeeEk/.kvvkEkkkkkEEEEk/..kk.kEkkkkkkkk./......kEYYeEk.../.......kYweEk.../.......keeeEk.../.......kEEEEk.../........kkkk....",
        [Module.Four] = ".......kYook..../.......koook..../.......kooOk..../......kkkkk.kkk./.....kuuk..kYook/..kkkkkkkkkkoook/.kvvuukuuuuuooOk/kvvvvuukkkkkkkk./kvvvvuuukkk.kkk./.kvvkkkkuuukYook/..kkkuukkkkuoook/.....kkkk..kooOk/......kuukk.kkk./.......kYook..../.......koook..../.......kooOk....",
        [Module.Eight] = ".....kkk..kkk.../....kppakkppak../....kaaAkkaaAk../.....kkk..kkk.../.......kkk..kkk./.kk...kppakkppak/kvvk..kaaAkkaaAk/vvvvk..kkk..kkk./vvvvk..kkk..kkk./kvvk..kppakkppak/.kk...kaaAkkaaAk/.......kkk..kkk./.....kkk..kkk.../....kppakkppak../....kaaAkkaaAk../.....kkk..kkk...",
        [Module.Both] = "................/................/...k........k.../..kck......kok../.kcck......kook./kccckk.kk.kkoook/cccccckwwkoooooo/CCCCCCwwwwYYYYYY/cccccckwwkoooooo/ktttkk.kk.kkOOOk/.kttk......kOOk./..ktk......kOk../...k........k.../................/................/................",
        [Module.Trident] = ".........k....../........kyk...../...kkkkkkyyk..../..kyyyyyyyYyk.../.kyykkkkkyyk..../.kyuk...kykk..../.kyuk....kkyk.../kkyukkkkkkkyykk./YYYYYYYYYYYYYYwk/kkuukkkkkkkyykk./.kyuk....kkyk.../.kyuk...kykk..../.kyykkkkkyyk..../..kuuuuuuuYyk.../...kkkkkkyyk..../........kyk.....",
        [Module.Hexagon] = ".......kk......./......kqqk....../.....kqqqqk...../.kkkkkqqqqkkkkk./kqqqqkkkkkkqqqqk/.kqqkkMMMMkkqqk./.kqqkkMwwMkkqqk./..kkkMwwwwMkkk../..kkkMwwwwMkkk../.kmmkkMwwMkkmmk./.kmmkkMMMMkkmmk./kmmmmkkkkkkmmmmk/.kkkkkmmmmkkkkk./.....kmmmmk...../......kmmk....../.......kk.......",
        // Utility
        [Projectile.FarCast] = "................/................/...........k..../.........kkykk../........kykokyk./kk.......kyYokk./vvk.kk.kkoYwYyok/vvgkcckccyYwwwYy/vvgkttkttoYwwwYy/ggk.kk.kkoYwYyok/kk.......kyYokk./........kykokyk./.........kkykk../...........k..../................/................",
        [Projectile.LeapCast] = "..kkkmmmmmmkkk../.kmmmmmmmmmmmmk./kmmzzzzzzzzzzmmk/kmmzzzzYyzzzzmmk/.kmmmmmwYmmmmmk./..kkkmmyommkkk../.....kkokkk...../.......kk......./.....kkrrkk...../....krrrrrrk..../...kkrkkkkrkk.../..krrrkwwkrrrk../..krrrkwwkrrrk../...kkrkkkkrkk.../....krrrrrrk..../.....kkrrkk.....",
        [Projectile.Wall] = "..k..kkkkkk..k../.kckkiibBbBkkck./.kckkiibBbBkkck./..k.kiibbbBk.k../..k.kBBBBBBk.k../.kckkiibBbBkkck./.kckkiibBbBkkck./..k.kiibbbBk.k../..k.kBBBBBBk.k../.kckkiibBbBkkck./.kckkiibBbBkkck./..k.kiibbbBk.k../..k.kBBBBBBk.k../.kckkiibBbBkkck./.kckkiibBbBkkck./..k..kkkkkk..k..",
        [Projectile.Platform] = ".......kk......./......kwwk....../......kwck....../.....kooook...../......kook....../......kggk....../.kkkkkkggkkkkkk./kCCCCCCCCCCCCCCk/kbbbBbbbBbbbBbbk/kbbbBbbbBbbbBbbk/kBBBBBBBBBBBBBBk/.kkkkkkkkkkkkkk./.kk..kk..kk..kk./kcckkcckkcckkcck/.kk..kk..kk..kk./................",
        [Module.BloodMagic] = "......krk......./......krk......./.....kprrk....../....kpprrrk...../....kprrrrrk..../...kpprrwyrrk.../..kpprrwwrrrrk../..kprrwwyrrrRk../.kpprwwwwwyrRRk./.kprrrrwwyrrRRk./.kprrrwwrrrrRRk./.krrrrwyrrrRRRk./..krrrrrrrRRRk../...krrrRRRRRk.../....kkRRRRkk..../......kkkk......",
        [Module.Again] = "................/....kkkkkkkk..../..kkllllllllk.../.klleeeeeeeeek../.kllkkkkkkkkeek./kkllkk.....keek./llllllk....keek./kllllk.....keek./.kllk......keek./.kkkk.kkkk.kkkk./kyyyykvvvvkvvvvk/kyYYykvddvkvddvk/kyYYykvddvkvddvk/kyyyykvvvvkvvvvk/.kkkk.kkkk.kkkk./................",
        // Other
        [Module.AddTrigger] = ".k....kak....k../kakk..kak..kkak./.kaakkaaakkaak../.kaaakaaakaaak../..kaaaapaaaak.../...kaappwpaak.../kkkaapwwwpaakkkk/aaaaapwwwwpaaaaa/kkkaappwwpaakkkk/...kaaappaakkk../..kaaakaakakek../.kaakkkaakkkekkk/kakk..kakkeeeeek/.k....kakkkkekkk/.......k...kek../...........kkk..",
        [Module.AddTimer] = "....kkkkkk....../..kkddddddkk..../.kddwwggwwddk.../.kdwwwkwwwwdk.../kdwwwwkwwwwvdk../kdwwwwkwwwwvdk../kdgwwwkwwwwgdk../kdgwwwkkkkwvdk../kdwwwwwwwwwvdk../kdwwwwwwwwvkkk../.kdwwwwwwvvkek../.kddvvvvvkkkekkk/..kkdddddkeeeeek/....kkkkkkkkekkk/...........kek../...........kkk..",
        [Module.AddLast] = "....kkkkkk....../..kkvwwwwvkk..../.kvwwwwwwwwvk.../.kwwwwwwwwwvk.../kvwwwwwwwwwvgk../kvwkkkwwkkkvgk../kvwkrkwwkrkvgk../kvwkkkwwkkkvgk../.kwwwwkkwwvgk.../..kvwwwwwvgkkk../..kvwkwkwkgkek../..kvwkwkwkkkekkk/...kvvgvgkeeeeek/....kkkkkkkkekkk/...........kek../...........kkk..",
        [Module.Twice] = "......kkkkkkkkk./.....kvvvvvvvvvk/.....kvBBBBBBBvk/.....kvBBBBuBBvk/kkkkkkvBBBuBBBvk/kkkkkkkkkkkuBBvk/kwwwwwwwwwkBBBvk/kwbbbbbbbwkBBBvk/kwbbbbYbbwkBBBvk/kwbbbYbbbwkvvvvk/kwbbYYYbbwkkkkk./kwbbbYbbbwkk..../kwbbYbbbbwkk..../kwbbbbbbbwkk..../kwwwwwwwwwkk..../kkkkkkkkkkkk....",
        [Module.Halves] = ".......kk......./.....kkwwkk...../...kkYowwookk.../..kYYYYkkoooOk../.kYYYYYwwYoooOk./.kYYwYYwwYoooOk./kYYYYYYkkYoooOOk/koYYYYYwwooooOOk/kooYYYowwooooOOk/kooooookkoooOOOk/.kooooowwooOOOk./.kOoooowwoOOOOk./..kOOOOkkOOOOk../...kkOOwwOOkk.../.....kkwwkk...../.......kk.......",
        [Module.Quarters] = ".....kk..kk...../...kkYekkeekk.../..kYYYYkkeeeEk../.kYYYYYkkYeeeEk./.kYYwYYkkYeeeEk./kYYYYYYkkYeeeEEk/keYYYYYkkeeeeEEk/.kkkkkk..kkkkkk./.kkkkkk..kkkkkk./keeYYYekkeeeeEEk/keeeeeekkeeeEEEk/.keeeeekkeeEEEk./.kEeeeekkeEEEEk./..kEEEEkkEEEEk../...kkEEkkEEkk.../.....kk..kk.....",
        // Passive
        [Module.Torch] = "......krk......./.....krrk.k...../....kkrookrk..../...krkroyork..../...krroyyork..../...kroyYYyork.../...kroyYwYork.../...kroyYwYork.../....kroYYork..../....kuuuuuuk..../.....knnnNk...../.....knnNk....../.....knnNk....../.....knnNk....../.....knnNk....../......kNk.......",
        [Module.SparkTorch] = ".k....kwk...k.../kik..kwwk.kkik../.kk..kiwkkikk.../.kikkiwwwikk.k../..kikkkwwkkikik./..kkkiwwkikk.k../.kvvkiwk.kvvk.../.kvvkkwk.kvvk.../.kgvkkwk.kvgk.../.kgvvkbkkvvgk.../..kgvvvvvvgk..../...kggggggk...../....kkvgdk....../.....kvgdk....../.....kvgdk....../.....kdddk......",
        [Module.Shield] = "....kkkCCkkk..../...kCCCCCccck.../..kCCkkkkkkcck../.kCkkkwwwwkkkck./kCCk.kwwttk.kcck/kCk..kwwwwk..kck/kCk.kooooook.kck/CCk.kooooook.kcc/CCk..kooook..kcc/kck..kggggk..kck/kck..kgkkgk..kck/kcck.kgkkgk.kcck/.kckk.k..k.kkck./..kcckkkkkkcck../...kcccccccck.../....kkkcckkk....",
        [Module.FrontShield] = ".......kCbbk..../.......kCCbbk.../..kkk...kkCCbk../.kwwwk....kCbbk./.kwttk.....kCbk./.kwwwk.....kCbbk/koooook....kCCbk/koooook....kCCbk/koooook....kCCbk/.koook.....kCCbk/.kgkgk.....kCbbk/.kgkgk.....kCbk./..k.k.....kCbbk./........kkCCbk../.......kCCbbk.../.......kCbbk....",
        [Module.Ghost] = "...kkkkk......../..kwwwwwk......./.kwwwwwwvk....../kwwwwwwwwvk...../kwwkkwkkwvk...../kwwkkwkkwvk.k.../kwwwwwwwwvkkykk./kwwwwwwwggggYwyk/kwwwwvwgggddykk./kwwwwwvwgvkkk.../kwwwwwwwwvk...../kwwwwwwwwvk...../kwwvwwwvwvk...../kwvkwwvkvvk...../kvk.kvk.kvk...../.k...k...k......",
    };

    // Flush with the top right corner, so only the left and bottom sides need the dark outline
    const string TriggerBadge = "kakkakka/kkakakak/kkkawakk/kaawwwaa/kkkawakk/kkakakak/kakkakka/.kkkkkkk";
    const string TimerBadge = ".kvwwwvk/kvwwkwwv/kwwwkwww/kwwwkkkw/kwwwwwww/kvwwwwwv/.kvwwwvk/..kkkkk.";

    static readonly Dictionary<Part, Texture2D> made = new Dictionary<Part, Texture2D>();

    static Part Base(Part p) =>
        p == Projectile.Trigger ? Projectile.Bolt :
        p == Projectile.Timed ? Projectile.Bolt :
        p is Projectile { of: not null } one ? one.of :
        p;

    static string Badge(Part p) =>
        p == Projectile.Trigger ? TriggerBadge :
        p == Projectile.Timed ? TimerBadge :
        p is Projectile { of: not null } one ? one.timer > 0 ? TimerBadge : TriggerBadge :
        null;

    public static Texture2D Of(Part p)
    {
        if (made.TryGetValue(p, out var ready)) return ready;
        var pixels = new Color32[Side * Side];
        Stamp(pixels, Drawings[Base(p)], 0);
        var badge = Badge(p);
        if (badge != null) Stamp(pixels, badge, Side - badge.IndexOf('/'));
        var picture = new Texture2D(Side, Side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        picture.SetPixels32(pixels); picture.Apply();
        return made[p] = picture;
    }

    static void Stamp(Color32[] pixels, string drawing, int left)
    {
        var rows = drawing.Split('/');
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                if (rows[y][x] == '.') continue;
                uint c = Palette[rows[y][x]];
                pixels[(Side - 1 - y) * Side + left + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);   // textures start at the bottom
            }
    }
}
