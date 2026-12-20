# Defend the North Pole — asset resources

Researched **20 December 2026** against [Todo.md](Todo.md). **22 candidates: 17 free/free-tier packs and 5 paid packs**, with paid upgrades retained for inspiration. Prices are the USD amounts displayed when checked; sales, tax and regional prices can change.

The images below are local copies of publisher previews, so this document can be browsed offline. Keep the accompanying [Docs/ResourceImages](Docs/ResourceImages) folder with it. Creators retain their image rights; exact preview URLs and credits are recorded in [Sources.json](Docs/ResourceImages/Sources.json). A publisher's overview may show paid extras; the text identifies what is actually free.

These are researched candidates, **not imported or tested in our Unity 6000.6.8f1 project**. Rig and compatibility details are publisher claims. The proposed DtNP uses are our suggestions. Existing Santa, dwarf, gingerbread, pixie and tree assets remain our starting point.

## Best starting points

| Need from Todo.md | First assets to inspect | Why |
| --- | --- | --- |
| Coalcap Gnome, tools and work poses — Steps 3, 10, 15 | [Adventurers](#2-kaykit-adventurers), [animated characters](#3-quaternius-ultimate-animated-character-pack), [RPG tools](#16-kaykit-rpg-tools-bits) | Free rigs and tool attachments; the paid Adventurers engineer is particularly relevant. |
| Queen Isolde and Mirror-Ice Knight — Step 24 | [Modular Women](#4-quaternius-ultimate-modular-women-pack), [Adventurers](#2-kaykit-adventurers), [Fantasy Kingdom](#22-synty-polygon-fantasy-kingdom) | Female and knight bases; all need Court-specific clothing/material work. |
| Aurora, the required playable unicorn — Steps 24–25 | [Free unicorn](#5-t-allen-studios-low-poly-animated-unicorn), [paid Baby Unicorns](#18-vosko-apps-baby-unicorns) | Free option has a walk loop; paid option advertises a much fuller animation set. |
| Penguin Porter — Step 24 | [Soresa winter sampler](#7-soresa-free-stylized-winter-sampler) | Free rigged penguin with idle, waddle and flap. |
| Frozen Ribbon River, Blackbell Quarry, Moonveil — Steps 19–21 | [Cenji winter nature](#8-cenji-low-poly-winter-nature-pack), [Quaternius nature](#9-quaternius-ultimate-nature-pack), [Ice Kingdom](#19-toyforge-ice-kingdom) | Snow, cliffs, frozen water, crossings and crystal/ice architecture. |
| Economy, Workshop, café and parcel objectives — Steps 14–18 | [Resource Bits](#15-kaykit-resource-bits), [RPG tools](#16-kaykit-rpg-tools-bits), [Restaurant Bits](#17-kaykit-restaurant-bits), [Holiday Bits](#11-kaykit-holiday-bits) | Coherent low-poly materials, equipment, food, gifts and train pieces. |
| Dwarf forge, mines and headquarters — Steps 10, 13, 15 | [Frostpeak](#20-neksoos-frostpeak-dwarven-kingdom) | Paid pack with a free sample; strong industrial winter inspiration. |

## Free characters and animation bases

### 1. KayKit: Free Sample Pack for Unity

![KayKit Unity sample: rigged mannequin characters and prototype props](Docs/ResourceImages/kaykit-unity.jpg)

**FREE · Kay Lousberg · Unity Asset Store** — [Asset page](https://assetstore.unity.com/packages/3d/environments/kaykit-free-sample-pack-for-unity-290681)

- **Contents:** two FBX characters with Mecanim Humanoid avatars, **161 animations**, 12 props and 14 prefabs. The listing supports Built-in and URP.
- **DtNP use:** cheap stand-ins for work/combat/death states and army orders while final art is prepared; Steps 3, 10–12 and 15. The mannequins could also inspire toy units in Step 26.
- **Fit / work:** these are prototype characters rather than finished Christmas inhabitants. Test animation retargeting against our existing rigs; do not replace our movement or networking with a sample controller.
- **Licence:** Standard Unity Asset Store EULA, as listed on this Unity version of the pack.

### 2. KayKit: Adventurers

![KayKit Adventurers character and equipment overview](Docs/ResourceImages/adventurers.jpg)

**FREE base; paid EXTRA/SOURCE tiers · Kay Lousberg** — [Asset page](https://kaylousberg.itch.io/kaykit-adventurers)

- **Free contents:** five rigged, textured, animated fantasy characters, basic movement and 25+ weapons/accessories; FBX and glTF. More motions are available through the linked free KayKit Character Animations.
- **DtNP use:** knight → Mirror-Ice Knight proxy; mage → Court spellcaster proxy; axes, shields and staffs → equipment prototypes. Steps 10, 15–16 and 24.
- **Paid inspiration:** EXTRA adds the **Engineer**, Druid and larger Barbarian. The engineer's beard, goggles, backpack and tools are a useful starting point for Coalcap Gnome, but **he is not in the free tier**. EXTRA was US$3.97 on sale when checked; SOURCE US$5.97.
- **Licence / work:** CC0. Recolour and adapt silhouettes for winter/team identity; SOURCE is needed for the supplied editable Blender files.

![Paid EXTRA-tier engineer, shown separately from the free Adventurers](Docs/ResourceImages/adventurers-2.jpg)

### 3. Quaternius: Ultimate Animated Character Pack

![Quaternius collection of low-poly animated fantasy and worker characters](Docs/ResourceImages/characters.jpg)

**FREE · Quaternius · CC0** — [Asset page](https://quaternius.com/packs/ultimatedanimatedcharacter.html)

- **Contents:** 50+ animated characters; FBX, OBJ and Blender files. The preview includes workers, elves, goblins, fantasy and everyday costumes.
- **DtNP use:** Coalcap worker proportions, neutral villagers and campaign NPCs; Steps 10, 22–23 and 26. Good variety for quick army readability experiments.
- **Fit / work:** a simpler, blockier style than our refined Santa. Review individual rigs and available clips before choosing one; the page does not enumerate a uniform animation set for every character. Use FBX/Blender for animation, rather than OBJ.

### 4. Quaternius: Ultimate Modular Women Pack

![Ten stylized female character designs from Quaternius](Docs/ResourceImages/women.jpg)

**FREE · Quaternius · CC0** — [Asset page](https://quaternius.com/packs/ultimatemodularwomen.html)

- **Contents:** ten characters, 24 animations, four interchangeable model sections per character and an included Humanoid-rig version; FBX, glTF and Blender formats are described.
- **DtNP use:** bases for Queen Isolde, Mrs Claus and mission NPCs; Steps 24–26. The dress/witch silhouettes offer a starting point for a winter sovereign.
- **Fit / work:** no finished Snow Queen or Mrs Claus is promised. Add the cloak/apron, crown, staff and winter palette, then inspect deformation and visibility at our RTS camera distance.

### 5. T Allen Studios: Low Poly Animated Unicorn

![Free white and purple unicorn with its advertised idle pose and walk animation](Docs/ResourceImages/unicorn.jpg)

**FREE / name your price · T Allen Studios** — [Asset page](https://t-allen-studios.itch.io/low-poly-animated-unicorn)

- **Contents:** rigged low-poly unicorn, **idle pose and walk loop**, supplied in `AnimatedUnicorn.zip`. The page says it was made in Blender but does not specify the archive's export formats.
- **DtNP use:** direct free candidate for Aurora's first movement prototype; Steps 24–25.
- **Missing:** gallop and looping idle are still marked “Coming Soon” on the page. Charge, impact, healing, hit and defeat work remains; this is not the full required Aurora animation set.
- **Licence:** the author explicitly permits free and commercial projects, with credit optional. No named CC licence is stated; retain the included terms when acquiring it.

### 6. Quaternius: Ultimate Animated Animal Pack

![Animated horse, deer, fox, wolf and other low-poly animals](Docs/ResourceImages/animals.jpg)

**FREE · Quaternius · CC0** — [Asset page](https://quaternius.com/packs/ultimateanimatedanimals.html)

- **Contents:** 12 animals, each advertised with more than 12 animations, including walk, gallop, attack, death, kicks and jump; FBX, glTF and Blender formats.
- **DtNP use:** a horse as an alternate Aurora base, deer/stag as a Rudolph starting point, and wildlife for Moonveil/campaigns; Steps 24–26.
- **Fit / work:** the horse needs a horn, Aurora's mane/hoof guards and support effects; a stag needs reindeer-specific refinement and Rudolph's nose/harness. Animal skeletons need their own animation setup rather than Humanoid retargeting. Confirm the exact chosen animal's clips.

### 7. Soresa: Free Stylized Winter Sampler

![Soresa winter sampler scene with snowy trees, props and penguin](Docs/ResourceImages/winter-sampler.jpg)

**FREE · Soresa Assets** — [Asset page](https://soresa-assets.itch.io/free-stylized-winter)

- **Contents:** 16 models: 15 static winter props and a **rigged/skinned penguin with idle, waddle and flap loops**. FBX + GLB; static models have two LODs. Includes a Unity setup script and URP foliage shader.
- **DtNP use:** the strongest direct free Penguin Porter candidate found, plus sled, fence, gifts, crystals and snowy vegetation; Steps 19–21 and 24.
- **Fit / work:** add hat/tool belt and worker actions, tool attachment points, damage/death and hauling behaviour. The paid full pack's animated fox/reindeer are **not** included in this free sample.
- **Licence / provenance:** publisher permits personal/commercial projects and prohibits asset redistribution. Listing discloses AI assistance. Unity 6 URP compatibility is publisher-reported, not verified here.

![The actual 16-model free sample inventory, including the penguin](Docs/ResourceImages/winter-sampler-2.jpg)

## Free terrain, buildings and festive scenery

### 8. Cenji: Low Poly Winter Nature Pack

![Snowy forest, frozen waterfall and winter environment pieces](Docs/ResourceImages/winter-nature.jpg)

**FREE FBX + GLB; paid Blender source · Cenji** — [Asset page](https://cenjiyt.itch.io/low-poly-winter-nature-pack-100-free-assets)

- **Contents:** 100 assets: snowy evergreens, bare trees/logs, rocks/cliffs, snow terrain/path pieces, ice/frozen water, plants, structures and landmarks. Includes bridges, a cave entrance, frozen waterfall and ice arch.
- **DtNP use:** particularly close to **Frozen Ribbon River**, **Blackbell Quarry**, snowy island crossings and Moonveil landmarks; Steps 19–21 and 25. A strong first terrain kit to evaluate.
- **Free/paid boundary:** all 100 FBX and GLB assets are free; the editable Blender project is sold separately.
- **Licence / work:** custom Cenji licence permits commercial use/modification, optional credit, no standalone asset redistribution. Ice transparency/materials need URP setup; fitted colliders, pathfinding and buildable slopes still need our validation.

![Winter fences, direction signs and wooden bridge pieces](Docs/ResourceImages/winter-nature-2.jpg)

### 9. Quaternius: Ultimate Nature Pack

![Quaternius trees, snowy trees, rocks, vegetation and logs](Docs/ResourceImages/nature.jpg)

**FREE · Quaternius · CC0** — [Asset page](https://quaternius.com/packs/ultimatenature.html)

- **Contents:** 150 nature models in FBX, OBJ and Blender formats; the overview shows several tree styles, snowy trees, rocks, stumps and vegetation.
- **DtNP use:** lightweight extra scenery for Hearthwood, quarry outcrops and map-designer brushes; Steps 19–21.
- **Fit / work:** a clean, broad low-poly palette. Add collision and snow variants where needed. Keep our current harvestable Tree_02 and its fall/stump/regrowth logic; decorative tree art alone does not provide harvesting behaviour.

### 10. Kenney: Holiday Kit

![Kenney's snowy cabins, Christmas trees, gifts and festive scenery](Docs/ResourceImages/kenney-holiday.jpg)

**FREE · Kenney · CC0** — [Asset page](https://kenney.nl/assets/holiday-kit)

- **Contents:** 100 files in the current Holiday Kit, with a holiday village preview showing cabins, festive trees, gifts and snow scenery. The page flags animation support without listing individual animated assets.
- **DtNP use:** northern villages, decorative settlements, parcel destinations and small map-editor props; Steps 18–23.
- **Fit / work:** highly stylized, readable forms. Confirm the downloaded inventory/formats and which parts animate before selecting production assets. Finished houses still need our construction, health, ownership and entrance/collision setup.

### 11. KayKit: Holiday Bits

![KayKit holiday props including presents, snowballs, train pieces and festive snacks](Docs/ResourceImages/holiday.jpg)

**FREE base; paid EXTRA/SOURCE tiers · Kay Lousberg · CC0** — [Asset page](https://kaylousberg.itch.io/holiday-bits)

- **Free contents:** 55+ holiday models; the listing describes presents, Christmas tree, train/tracks, festive snacks, snowman, snowballs, snowball cannon and gingerbread pieces. OBJ, FBX and glTF.
- **DtNP use:** Parcel Mortar payloads, gift-cart objectives, Aurora Express scenery, café snacks and Gingerbread Vale prototypes; Steps 15–19 and 26.
- **Paid inspiration:** EXTRA adds 30+ assets, including more gingerbread walls and platform pieces; SOURCE adds editable Blender files. Do not assume all gingerbread construction pieces are free.
- **Fit / work:** props provide art, not a working train, projectile or artillery system. Preserve our existing animated snowmen and gingerbread worker.

### 12. KayKit: Medieval Hexagon Pack

![KayKit hexagonal terrain, road, river and coast tiles](Docs/ResourceImages/hexagon.jpg)

**FREE base; paid EXTRA/SOURCE tiers · Kay Lousberg · CC0** — [Asset page](https://kaylousberg.itch.io/kaykit-medieval-hexagon)

- **Free contents:** 200+ models, including road/river/coast tiles, buildings and nature props; FBX, glTF and OBJ. Buildings include mines, workshops and barracks, with four team colours.
- **DtNP use:** especially useful for the **Twelve Nights territory map**, map-selection illustrations or a tiled designer experiment; Steps 19–21 and 25.
- **Paid inspiration:** EXTRA adds 150+ assets, including units, horses, vehicles and alternative biome/season textures. Those additions are not free.
- **Fit / work:** hexagonal, board-game proportions differ from our walkable landscape. Best treated as a separate map style or campaign-map layer, rather than assuming the current navigation fits these tiles.

### 13. Poly Ronin: Low Poly Wooden House In The Snow

![Warmly lit wooden cabin in a snowy low-poly forest](Docs/ResourceImages/house-snow.jpg)

**FREE · Poly Ronin · Unity Asset Store** — [Asset page](https://assetstore.unity.com/packages/3d/environments/low-poly-wooden-house-in-the-snow-310613)

- **Contents:** snowy wooden-house environment. The listing declares Built-in, URP and HDRP compatibility for Unity 6000.0.26f1.
- **DtNP use:** isolated village home, rescue destination, early Hearth Lodge appearance or Porters' Lodge inspiration; Steps 13, 19, 23–24.
- **Fit / work:** close to the warm-window/cold-snow contrast already used in DtNP. Check actual entrance clearance, interior availability, collision and modularity; the store description does not establish those gameplay requirements.
- **Licence:** Standard Unity Asset Store EULA. No character rig or gameplay system is claimed.

### 14. Toyforge: Cozy Winter Free Sampler

![Toyforge free sample with snow cottage, snowman, gifts, igloo and crystals](Docs/ResourceImages/cozy-sampler.jpg)

**FREE · Toyforge** — [Asset page](https://toyforge.itch.io/cozy-winter-free-low-poly-sampler)

- **Contents:** 12 props spanning a snow cottage, snowman, gifts, lantern, snowy pine, ground, elf house, teddy bear, snowmobile, fir cluster, igloo and crystals. FBX + GLB, three palette themes and emission masks.
- **DtNP use:** test a consistent winter palette; Court crystal props, small elf settlements and Toyroom Brigade visual inspiration; Steps 19–21, 24 and 26.
- **Fit / work:** static scenery; no teddy-bear rig or character animation is promised. It is also a useful no-cost visual sample before considering the paid Ice Kingdom below.
- **Licence / provenance:** personal/commercial use permitted; no standalone asset redistribution. Publisher discloses AI-assisted Blender scripting.

## Free economy, Workshop and café props

### 15. KayKit: Resource Bits

![Low-poly bundles of wood, stone, metals, fuel and other resource props](Docs/ResourceImages/resources.jpg)

**FREE base; paid EXTRA/SOURCE tiers · Kay Lousberg · CC0** — [Asset page](https://kaylousberg.itch.io/resource-bits)

- **Free contents:** 75+ resource/material models including wood, stone, metals, textiles and fuel; FBX, glTF and OBJ.
- **DtNP use:** visible supplies at mines/stockpiles, hauled resource bundles, production inputs and rendered HUD icons; Steps 10 and 14–15.
- **Paid inspiration:** EXTRA adds 55+ assets in money, gems, containers and food. In particular, do **not** count a complete coin/gem set as free; it could nevertheless inform Jingle Coins and dust art.
- **Fit / work:** single-atlas low-poly style suits RTS readability. These are models; our wallets, resource transactions and UI labels still supply their meaning.

### 16. KayKit: RPG Tools Bits

![Low-poly work tools and equipment for mining, building and crafting](Docs/ResourceImages/tools.jpg)

**FREE base; paid EXTRA/SOURCE tiers · Kay Lousberg · CC0** — [Asset page](https://kaylousberg.itch.io/rpg-tools-bits)

- **Free contents:** 45+ tools/equipment: pickaxe, hammer, axe, wrenches, mallet, anvil, lantern, hand tools, scissors and blueprints; OBJ, FBX and glTF.
- **DtNP use:** Coalcap's readable job tool, Blackbell Forge equipment, repair/build attachments and lantern upgrades; Steps 10 and 15–16.
- **Animation link:** the page links KayKit Character Animations and says 28 tool motions were added. Retargeting and hand contacts need checking on our gingerbread/dwarf rigs.
- **Paid inspiration:** EXTRA adds fishing and lockpicking items. Equipment meshes do not include DtNP job logic, damage or harvesting rules.

### 17. KayKit: Restaurant Bits

![Low-poly kitchen equipment, counters, tables, ingredients and food](Docs/ResourceImages/restaurant.jpg)

**FREE base; paid EXTRA/SOURCE tiers · Kay Lousberg · CC0** — [Asset page](https://kaylousberg.itch.io/restaurant-bits)

- **Free contents:** 140+ kitchen/food models, including food in different preparation states; FBX, glTF and OBJ.
- **DtNP use:** Cocoa & Crumbs serving counter and kitchen fittings, support-meal props and Biscuit Butler supplies; Step 17, with campaign use in Step 23.
- **Paid inspiration:** EXTRA adds 75+ models for ice-cream/pizza themes; editable Blender files are in SOURCE.
- **Fit / work:** select a few readable props rather than furnishing a detailed interior invisible from the RTS camera. The custom coffee-pot kiosk, biscuit awning, trolley, recipes and buffs still need making.

## Paid assets and visual inspiration

These are retained deliberately for inspiration as well as possible purchases. Their prices are snapshots, not purchase recommendations. No assets have been bought or added to a Unity account.

### 18. Vosko Apps: Baby Unicorns

![Three cute rigged unicorn characters in pastel colour schemes](Docs/ResourceImages/baby-unicorns.jpg)

**PAID · US$6.99 sale / US$9.99 regular when checked** — [Asset page](https://voskoapps.itch.io/baby-unicorns-pack)

- **Contents:** three unicorns; **15 animations each**, including walk, trot, gallop, attack, magic, hit and death. Advertises a 25-bone rig, horn-tip anchor, two LODs, FBX/GLB and a Unity 6 Built-in/URP package.
- **DtNP use:** closest animation-complete Aurora starting point in this shortlist; Steps 24–25. Magic could support Moonwell Grace presentation, with our own ability logic.
- **Fit / work:** baby proportions differ from an elite Frostmane. Rework palette/mane/equipment, evaluate the roughly 19k-triangle main meshes and test locomotion/charge collisions in our game. “Magic” is not proof of the required healing pose.
- **Licence / provenance:** custom commercial-use/modification permission, no asset redistribution or AI training. Publisher discloses AI-generated initial concepts/sculpts followed by authored topology, rigging and animation.

### 19. Toyforge: Ice Kingdom

![Low-poly ice palace, crystal towers, frozen bridges and winter buildings](Docs/ResourceImages/ice-kingdom.jpg)

**PAID · US$9.99 when checked** — [Asset page](https://toyforge.itch.io/ice-kingdom-low-poly-fantasy-ice-castle-pack-41-props-3-colour-themes)

- **Contents:** 41 props: ice palace, modular walls/gatehouse, bridge, stairs, throne, shrine, fountain, crystal lamps, rune stone, portal, ice terrain and winter wildlife. FBX, GLB and Blender sources; listing advertises Built-in/URP setup and emission.
- **DtNP use:** strong visual direction for **Aurora Palace, Mirror Barracks, Moonwell Pavilion** and Moonveil; Steps 19 and 24–25. The free Cozy Winter sampler above allows a palette/scale comparison first.
- **Fit / work:** the ice knight is a **statue**, not a promised rigged troop. Wildlife rigs/animations are not specified. Buildings need DtNP footprints, access and construction integration.
- **Licence / provenance:** no named licence text appears on this product page; confirm the supplied licence before adoption. Publisher discloses AI-assisted procedural Blender work.

### 20. Neksoos: Frostpeak Dwarven Kingdom

![Dwarven snowy citadel, mine and foundry settlement](Docs/ResourceImages/dwarven.jpg)

**PAID full pack · US$3.49 sale / US$6.99 regular; FREE 15-model demo** — [Asset page](https://neksoos.itch.io/frostpeak-dwarven-kingdom)

- **Contents:** 110 models covering citadel, mine, foundry and winter props; 18 animated variants using object transforms. GLB/FBX/OBJ, Blender library and icons. Free sample includes rails, trolley, snowy pines, crystal spire and base landscape.
- **DtNP use:** **Bunkhouse Kiln, Dragon Furnace, Blackbell Forge**, quarry rails and coal-cart missions; Steps 10, 13, 15, 19 and 23.
- **Fit / work:** primarily buildings/props, not a rigged dwarf workforce. Publisher explicitly says Unity/Unreal editors were **not directly tested**; collision, navigation and gameplay are ours. Evaluate the free sample first.
- **Licence / provenance:** commercial use/modification permitted; keep source assets private, no standalone redistribution. Listing discloses AI-assisted modelling, animation, utilities and art direction.

### 21. Synty: POLYGON Viking Realm

![Snowy mountain hall and northern settlement from Viking Realm](Docs/ResourceImages/viking.jpg)

**PAID · US$149.99 when checked · Synty Store licence** — [Asset page](https://syntystore.com/products/polygon-viking-realm)

- **Contents:** 600+ prefabs, modular northern buildings, snow/ice, bridges, carts, forge props, aurora/blizzard effects and ten rigged characters. Unity 2022.3+ Built-in/URP package and FBX sources are listed.
- **DtNP use:** northern architecture, **Blackbell Quarry**, dwarf forge silhouettes, warm halls against blue snow and aurora art; Steps 13, 19, 24–26.
- **Rig boundary:** Mecanim-ready characters, **no character animations included**. Scene action poses do not change that. It needs our animation/controller setup.
- **Fit / work:** more detailed and martial than our Christmas characters. Most useful as a reference for modular building proportions, snow coverage and night lighting unless we choose a broader style shift. Store lists five seats per purchase quantity.

![Viking Realm rigged character designs; animation clips are not included](Docs/ResourceImages/viking-2.jpg)

### 22. Synty: POLYGON Fantasy Kingdom

![Modular low-poly castle architecture from Fantasy Kingdom](Docs/ResourceImages/fantasy-kingdom.jpg)

**PAID · US$349.99 when checked · Synty Store licence** — [Asset page](https://syntystore.com/products/polygon-fantasy-kingdom)

- **Contents:** 2,100+ prefabs, modular castles/houses with interiors, siege weapons/carts, workshop/market props and 22 characters including **Queen, Mage, Blacksmiths and Soldiers**. Unity package and FBX sources are listed.
- **DtNP use:** Queen Isolde base/royal silhouettes, Mirror Barracks, workshop stations, Parcel Mortar/cart ideas and readable fortification modules; Steps 13, 15–16 and 24.
- **Rig boundary:** characters support Mecanim, but **no animations are included**. Retexturing a queen does not by itself supply the cloak, spells or winter faction identity.
- **Fit / work:** a broad, expensive reference library rather than an immediate requirement. The free Unity Fantasy Kingdom demo has a **non-commercial** scope according to Synty's demo article; do not treat it as the commercial pack. Store lists five seats per purchase quantity.

![Fantasy Kingdom character designs and royal costume inspiration](Docs/ResourceImages/fantasy-kingdom-2.jpg)

Source for the separate demo limitation: [Synty's Fantasy Kingdom in Unity 6 article](https://syntystore.com/blogs/blog/fantasy-kingdom-demo-in-unity-6).

## Suggested evaluation order

1. Try **RPG Tools Bits + one free rigged worker** for Coalcap's work/attack poses; compare the paid Adventurers Engineer as an alternative.
2. Try **Cenji Winter Nature** in an isolated terrain test for a frozen river crossing and quarry ramp. Compare against current trees and twilight lighting before committing to a mixed style.
3. Compare the **free unicorn, Quaternius horse and paid Baby Unicorns** at actual gameplay scale. Choose based on rig quality and the missing Aurora animations as well as appearance.
4. Put the **free penguin, knight proxy and female character proxy** together for the first Court silhouette test. Use Ice Kingdom and Synty imagery as references while defining our own faction look.
5. Add a few **resources, gifts and café props** when the matching economy/production features are implemented.

Before adopting a pack, retain its download licence, check the selected free/paid inventory, and verify materials, animation, collision and performance in an isolated Unity copy. New visuals need the existing host-authoritative gameplay and network catalogue integration; they do not implement the roadmap systems themselves. This resource research does not mark any Todo.md step complete.
