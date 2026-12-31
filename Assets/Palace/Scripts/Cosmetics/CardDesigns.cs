using System;
using System.Collections.Generic;

namespace Palace
{
    // Every card back and banner. The pictures are in Resources/Backs and Resources/Banners, named after each id,
    // and were drawn in Blender (Art-Source/Blender). How the moving ones move is in LivingLooks.
    public static class CardDesigns
    {
        private const string House = "The House", Cloth = "The Haberdashery", Sweets = "The Sweet Shop", Toys = "The Toy Box", Wild = "Wild Things", Sky = "Big Skies",
                             Garage = "The Garage", Wonders = "Cabinet of Wonders", Jewels = "The Jeweller's Window", Vault = "The Vault", Tales = "Tall Tales",
                             Finishes = "Fine Finishes", Flags = "Flags of the World", Levels = "Level rewards";

        // The number only sets the order things are listed in, and 0 is free. The real prices are in ShopPrices.
        private static readonly (string id, int price, string name, string collection, string about)[] BackList =
        {
            ("back_oxblood", 0, "House Oxblood", House, "The house back: engraved enamel, gold wire and a shed on fire."),
            ("back_burgundy", 0, "Burgundy Chesterfield", House, "Buttoned leather off a good armchair, with a clay chip in the middle."),
            ("back_navy", 100, "Navy Chesterfield", House, "The other armchair, by the window."),
            ("back_emerald", 150, "House Emerald", House, "The house back in green, for anyone who's had enough of red."),
            ("back_midnight", 200, "House Midnight", House, "The house back in blue, for the games that run late."),
            ("back_premium_carbon", 800, "Milled Carbon", Garage, "Lacquered weave bolted into a milled alloy frame."),
            ("back_premium_neon", 800, "Last Orders", House, "The sign over the back bar."),
            ("back_premium_marble", 850, "Palazzo Marble", Finishes, "Black and white marble let into each other, with gold in the joins."),
            ("back_premium_gold", 900, "Gilded Filigree", Jewels, "Curls of gold wire laid by hand over black lacquer."),
            ("back_premium_damask", 900, "Plum Damask", Cloth, "Cut velvet flowers on plum satin, under a small gold crown."),
            ("back_premium_galaxy", 950, "Spade Nebula", Tales, "A spade picked out in stars, over clouds of coloured dust."),
            ("back_premium_dragon", 1000, "Dragonhide", Tales, "Scales all the way across, and something looking back."),
            ("back_premium_holo", 1000, "Prismatic Foil", Finishes, "Folded foil, and every fold throws a different colour."),
            ("cb_navy_stripes", 100, "Anchor Stripe", Cloth, "Sailcloth with a brass anchor button and rope round the edge."),
            ("cb_red_checks", 100, "Chequered Tile", Cloth, "Glazed tiles, cut by hand and set in pale grout."),
            ("cb_chevron", 100, "Pleated Chevron", Cloth, "Pleated ribbon in teal, cream and gold."),
            ("cb_argyle", 125, "Grandad's Jumper", Cloth, "Knitted stitch by stitch, with a leather patch where it wore through."),
            ("cb_waves", 125, "Rolling Tide", Sky, "Rolling water, enamelled one wave over another."),
            ("cb_camo", 125, "Canvas Camo", Cloth, "Layers of cut canvas with a cap badge sewn on."),
            ("cb_bubbles", 125, "Bubble Bath", Sky, "Soap bubbles going up through blue water."),
            ("cb_tartan", 150, "Highland Tartan", Cloth, "Woven wool with a kilt pin through it."),
            ("cb_honeycomb", 150, "Busy Bee", Wild, "Cells brimming with honey, and the bee who filled them."),
            ("cb_thunder", 150, "Stormbreak", Sky, "One gold bolt out of a sky full of storm clouds."),
            ("cb_starry", 200, "Stars on Strings", Toys, "A paper theatre, with gold stars let down on strings."),
            ("cb_tiger", 200, "Tiger's Claw", Wild, "Deep striped fur, and a claw on a leather cord."),
            ("cb_flames", 200, "Hot Rod", Garage, "Hand-painted flames on black paint, with pinstripes."),
            ("cb_pink_hearts", 100, "Satin Sweethearts", Toys, "Plump satin hearts on a quilted cushion."),
            ("cb_pastel_dots", 100, "Candy Buttons", Sweets, "Little sugar buttons, still on the paper."),
            ("cb_mint_dots", 100, "Peppermint Swirl", Sweets, "Swirled peppermints and fresh mint on green satin."),
            ("cb_lilac_stars", 100, "Lilac Lullaby", Toys, "Stuffed stars on soft lilac wool."),
            ("cb_clouds", 100, "Cotton-Wool Sky", Toys, "Cotton-wool clouds and a gold button of a sun."),
            ("cb_flowers", 125, "Daisies & Poppies", Wild, "Picked this morning. The ladybird came with them."),
            ("cb_paws", 125, "Walkies", Wild, "Paw prints pressed into sand, and a gold bone for good behaviour."),
            ("cb_sprinkles", 125, "Hundreds & Thousands", Sweets, "Thick pink icing, hundreds and thousands, and a doughnut."),
            ("cb_rainbow", 150, "After the Rain", Toys, "A felt rainbow between two clouds, with a few drops still falling."),
            ("cb_butterflies", 150, "Butterfly Cabinet", Wild, "Paper butterflies pinned to a pale blue board."),
            ("cb_pink_leopard", 200, "Leopard & Bow", Wild, "Pink leopard fur, tied up with a satin bow."),
            ("cb_rose_glitter", 200, "Rose Gold Glitter", Jewels, "Loose glitter round a rose-gold rose."),
            ("cb_anim_gold", 450, "Molten Filigree", Wonders, "Gold wire that never seems to cool."),
            ("cb_anim_hearts", 450, "Glass Hearts", Wonders, "Glass hearts, with little ones drifting up behind them."),
            ("cb_anim_rainbow", 500, "Silk Ribbons", Wonders, "Silk ribbons of every colour, streaming."),
            ("cb_anim_glitter", 500, "Mirror Ball", Wonders, "Throws coloured spots right round the room."),
            ("cb_anim_galaxy", 550, "The Great Spiral", Wonders, "A spiral of stars, slowly turning."),
            ("cb_anim_flames", 600, "Wall of Fire", Wonders, "Fire from one edge to the other."),
            ("cb_anim_violet_rift", 650, "Violet Fracture", Wonders, "Black glass, breaking open on violet light."),
            ("cb_anim_chrysalis", 650, "Chrysalis", Wonders, "A moth of violet light, opening its wings."),
            ("cb_anim_all_seeing", 700, "The All-Seeing", Wonders, "One great eye behind bronze lids, and a crowd of little ones."),
            ("cb_solid_black", 200, "Jet Lacquer", Finishes, "Black lacquer, polished until you can see your hand in it."),
            ("cb_solid_white", 200, "Mother-of-Pearl", Finishes, "The inside of a shell, with a gold shed on it."),
            ("cb_solid_royal", 200, "Royal Satin", Finishes, "Royal blue satin with a gold seal."),
            ("cb_solid_crimson", 200, "Crimson Hide", Finishes, "Red leather, gone soft with use."),
            ("cb_solid_forest", 200, "Forest Baize", Finishes, "The same green cloth as the table."),
            ("cb_solid_purple", 200, "Purple Velvet", Finishes, "Deep purple velvet. Try not to stroke it."),
            ("cb_solid_teal", 200, "Teal Glaze", Finishes, "Teal glaze and copper, straight from the kiln."),
            ("cb_solid_orange", 200, "Tangerine Enamel", Finishes, "Bright orange enamel and a silver shed."),
            ("cb_solid_pink", 200, "Bubblegum", Finishes, "Pink from edge to edge. Even the shed."),
            ("cb_harlequin", 600, "The Jester", Jewels, "Enamel diamonds in gold wire, and a mask with bells on."),
            ("cb_sunburst", 600, "Deco Sunrise", Jewels, "A sleepy gold sun with enamel rays."),
            ("cb_prism", 650, "Sapphire Fold", Jewels, "Folded blue crystal round one cut stone."),
            ("cb_circuit", 700, "Motherboard", Vault, "A green board, and a gold chip with a spade on it."),
            ("cb_laser_grid", 750, "The Heist", Vault, "A dark hall, a lot of lasers and something worth stealing."),
            ("cb_hex_shield", 750, "Hard Light", Vault, "Plates of light closing round a shield."),
            ("cb_cyber_circuit", 800, "Ultraviolet", Vault, "The same board, a hundred years from now."),
            ("cb_deep_space", 850, "The Ringed Planet", Tales, "A ringed planet and its moons, a long way from anywhere."),
            ("cb_mystic", 700, "Enchanter's Jewel", Tales, "A great violet stone in a cage of gold wire."),
            ("cb_moonlit", 800, "Moonlit Lake", Tales, "A full moon, a still lake and a swan who's up late."),
            ("cb_enchanted", 850, "Toadstool Wood", Tales, "Glowing toadstools in a wood that isn't on any map."),
            ("cb_wyvern", 900, "Wyvern's Hoard", Tales, "Green scales, and the emerald they're guarding."),
            ("cb_ruby_drake", 950, "Ruby Drake", Tales, "Red scales with a ridge of gold down the back."),
            ("cb_frost_crystal", 1000, "One Perfect Snowflake", Tales, "They're all different. This is the good one.")
        };

        private static readonly (string id, int price, string name, string collection, string about)[] BannerList =
        {
            ("banner_walnut", 0, "Carved Walnut", House, "The four suits cut into walnut and lined with brass."),
            ("banner_slate", 100, "Chiselled Slate", House, "The four suits, chiselled into slate."),
            ("banner_leather", 150, "Saddle Leather", House, "Stitched leather with two brass buckles."),
            ("banner_brass", 200, "Engraved Brass", House, "Polished brass, like the plate on a front door."),
            ("banner_supporter", 800, "Royal Filigree", Jewels, "Gold wire and a small crown on deep purple."),
            ("cbn_sunset", 100, "Sailing Home", Sky, "The sun going down between two sailing boats."),
            ("cbn_ocean", 100, "The Reef", Sky, "A bright reef, with the fish going by."),
            ("cbn_forest", 100, "Misty Pines", Sky, "Pines on misty ridges, cut from layered card."),
            ("cbn_pinstripe", 100, "Ace in the Pocket", Cloth, "A good suit, with a couple of cards in the top pocket."),
            ("cbn_chevron", 100, "Pleated Chevron", Cloth, "Pleated ribbon in teal, cream and gold."),
            ("cbn_racing", 125, "Racing Stripes", Garage, "White stripes on a red bonnet, and a shed for a number."),
            ("cbn_waves", 125, "Rolling Tide", Sky, "Rolling water, enamelled one wave over another."),
            ("cbn_camo", 125, "Canvas Camo", Cloth, "Layers of cut canvas, a cap badge and two dog tags."),
            ("cbn_checkered", 150, "Winner's Flag", Garage, "The one everybody wants to see first."),
            ("cbn_tartan", 150, "Highland Tartan", Cloth, "Woven wool with a kilt pin through it."),
            ("cbn_carbon", 150, "Milled Carbon", Garage, "Lacquered weave bolted into a milled alloy frame."),
            ("cbn_thunder", 150, "Stormbreak", Sky, "Three gold bolts out of a sky full of storm clouds."),
            ("cbn_starry", 200, "Stars on Strings", Toys, "A paper theatre, with gold stars let down on strings."),
            ("cbn_tiger", 200, "Tiger's Claw", Wild, "Deep striped fur and three good claws."),
            ("cbn_flames", 200, "Hot Rod", Garage, "Hand-painted flames on black paint, with pinstripes."),
            ("cbn_pink_hearts", 100, "Satin Sweethearts", Toys, "Plump satin hearts on a quilted cushion."),
            ("cbn_polka", 100, "Box of Bonbons", Sweets, "White bonbons, still in the box."),
            ("cbn_mint", 100, "Peppermint Swirl", Sweets, "Swirled peppermints and fresh mint on green satin."),
            ("cbn_lilac_stars", 100, "Lilac Lullaby", Toys, "Stuffed stars on soft lilac wool."),
            ("cbn_bubblegum", 100, "The Big Bubble", Sweets, "Sticks of gum, and the biggest bubble anyone's blown."),
            ("cbn_clouds", 100, "Cotton-Wool Sky", Toys, "Cotton-wool clouds and a gold button of a sun."),
            ("cbn_paws", 125, "Beach Walkies", Wild, "Paw prints along the sand, and a starfish nobody ate."),
            ("cbn_sprinkles", 125, "Hundreds & Thousands", Sweets, "Pink icing, hundreds and thousands, and three doughnuts."),
            ("cbn_flowers", 125, "Michaelmas Daisies", Wild, "Purple and white daisies, and a butterfly passing through."),
            ("cbn_rainbow", 150, "After the Rain", Toys, "A long felt rainbow with clouds at either end."),
            ("cbn_butterflies", 150, "Butterfly Cabinet", Wild, "Paper butterflies pinned to a pale blue board."),
            ("cbn_pink_leopard", 200, "Leopard & Bow", Wild, "Pink leopard fur, tied up with three satin bows."),
            ("cbn_rose_glitter", 200, "Rose Gold Glitter", Jewels, "Loose glitter round three rose-gold roses."),
            ("cbn_anim_gold", 450, "Molten Filigree", Wonders, "Gold wire that never seems to cool."),
            ("cbn_anim_hearts", 450, "Glass Hearts", Wonders, "Glass hearts, with little ones drifting up behind them."),
            ("cbn_anim_rainbow", 500, "Silk Ribbons", Wonders, "Silk ribbons of every colour, streaming."),
            ("cbn_anim_glitter", 500, "Mirror Ball", Wonders, "Throws coloured spots right round the room."),
            ("cbn_anim_neon", 550, "Last Orders", Wonders, "The sign over the back bar. It flickers a bit."),
            ("cbn_anim_galaxy", 550, "The Great Spiral", Wonders, "A spiral of stars, slowly turning."),
            ("cbn_anim_flames", 600, "Wall of Fire", Wonders, "Fire from one edge to the other."),
            ("cbn_anim_violet_rift", 650, "Violet Fracture", Wonders, "Black glass, breaking open on violet light."),
            ("cbn_anim_all_seeing", 700, "The All-Seeing", Wonders, "One great eye behind bronze lids, and a crowd of little ones.")
        };

        // What each event gives: its id, then the card back and the banner.
        private static readonly (string id, string back, string aboutBack, string banner, string aboutBanner)[] EventList =
        {
            ("winter", "Snow Globe", "The shed in a snow globe. Go easy on it.", "Candy Canes", "Candy canes and a green bow on a snowy ribbon."),
            ("newyear", "Stroke of Midnight", "Fireworks over the rooftops as the clock strikes twelve.", "Midnight Confetti", "Streamers and gold confetti over midnight blue."),
            ("valentine", "Heartbeat", "A ruby heart with its own beat running through it.", "Love Letters", "Four sealed envelopes and a scatter of petals."),
            ("clover", "Pot of Gold", "What was at the end of the rainbow.", "Lucky Horseshoe", "A bank of clover. One of them's lucky."),
            ("easter", "The Painted Egg", "One great painted egg in a nest of spring flowers.", "Easter Picnic", "A gingham cloth, a basket of eggs and spring flowers."),
            ("summer", "Seaside Lolly", "A striped lolly, starting to melt.", "Beach Day", "The beach from above: surf, towels and parasols."),
            ("halloween", "Grinning Lantern", "A grinning pumpkin under a big orange moon.", "Cobweb Corner", "Silver webs, a spider on her thread and two lanterns."),
            ("bonfire", "Bonfire Night", "Stacked high and burning well.", "Sparklers", "Three sparklers, fizzing in the dark.")
        };

        private static readonly (string id, string name)[] Countries =
        {
            ("england", "England"), ("scotland", "Scotland"), ("uk", "United Kingdom"), ("ireland", "Ireland"), ("poland", "Poland"), ("spain", "Spain"), ("france", "France"),
            ("germany", "Germany"), ("italy", "Italy"), ("usa", "USA"), ("netherlands", "Netherlands"), ("belgium", "Belgium"), ("luxembourg", "Luxembourg"), ("austria", "Austria"),
            ("switzerland", "Switzerland"), ("sweden", "Sweden"), ("norway", "Norway"), ("denmark", "Denmark"), ("finland", "Finland"), ("iceland", "Iceland"), ("greece", "Greece"),
            ("czechia", "Czechia"), ("hungary", "Hungary"), ("romania", "Romania"), ("bulgaria", "Bulgaria"), ("ukraine", "Ukraine"), ("russia", "Russia"), ("lithuania", "Lithuania"),
            ("latvia", "Latvia"), ("estonia", "Estonia"), ("armenia", "Armenia"), ("turkey", "Turkey"), ("japan", "Japan"), ("vietnam", "Vietnam"), ("india", "India"),
            ("nigeria", "Nigeria"), ("ivorycoast", "Ivory Coast"), ("mali", "Mali"), ("jamaica", "Jamaica"), ("colombia", "Colombia"), ("peru", "Peru"), ("chile", "Chile")
        };

        public static List<BackSkin> Backs()
        {
            var list = new List<BackSkin>();
            foreach (var d in BackList) list.Add(Make<BackSkin>(d.id, d.price, d.name, d.collection, d.about));
            foreach (var set in StrikeCollections.All) list.Add(Make<BackSkin>(set.BackId, set.Price(StrikeCollections.BackPrice), set.backName, set.name, set.line));
            foreach (var e in EventList) list.Add(Make<BackSkin>("cb_event_" + e.id, 1, e.back, EventName(e.id), e.aboutBack)); // 1 only so it doesn't count as free
            list.Add(LevelRewards.Earn(Make<BackSkin>(LevelRewards.Back, 1, "Aurora Wings", Levels, "Wings of northern light folded round a star.")));
            foreach (var (id, name) in Countries) list.Add(Make<BackSkin>("back_flag_" + id, 150, name, Flags, Silk)); // the long run of flags comes last
            return list;
        }

        public static List<BannerSkin> Banners()
        {
            var list = new List<BannerSkin>();
            foreach (var d in BannerList) list.Add(Make<BannerSkin>(d.id, d.price, d.name, d.collection, d.about));
            foreach (var set in StrikeCollections.All) list.Add(Make<BannerSkin>(set.BannerId, set.Price(StrikeCollections.BannerPrice), set.bannerName, set.name, set.line));
            foreach (var e in EventList) list.Add(Make<BannerSkin>("cbn_event_" + e.id, 1, e.banner, EventName(e.id), e.aboutBanner));
            list.Add(LevelRewards.Earn(Make<BannerSkin>(LevelRewards.Banner, 1, "Aurora Wings", Levels, "Wings of northern light folded round a star.")));
            foreach (var (id, name) in Countries) list.Add(Make<BannerSkin>("banner_flag_" + id, 100, name, Flags, Silk));
            return list;
        }

        private const string Silk = "Rippled silk in a gold frame, with a jewel at each corner.";

        private static string EventName(string id) => Array.Find(SeasonalEvents.All, e => e.Id == id).Name;

        private static T Make<T>(string id, int price, string name, string collection, string about) where T : CosmeticItem, new() =>
            new T { id = id, price = price, displayName = name, collection = collection, about = about };
    }
}
