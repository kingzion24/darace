# Do You Know Dar?

A free racing game on the real streets of Dar es Salaam, played in a phone browser. Pick a daladala, bodaboda or bajaji, get from A to B, and arrive first. The game suggests one road. It is not the fastest one.

Powered by Hareha Labs.

## Start here

New to the project, or Claude Code opening it for the first time? Read this part, then go to the section you need.

**What it is.** There are nineteen short races, called trips in the menu. Each goes from one known landmark to another: Posta to Mkapa Stadium, Ocean Road to Coco Beach over the Tanzanite Bridge, Sea Cliff to Millennium Towers, Coco Beach to the Kigamboni ferry at Kivukoni, Kariakoo to the same ferry along Sokoine Drive, Mlimani City to Kimara over the hills, and so on. The menu lists them by part of town: Town, Coast, Bagamoyo, Ubungo and South. A trip takes three to five minutes on its quicker roads. Each race has three real roads to the finish. You pick one and the game guides you along it. It suggests one that is not the fastest, so people who know Dar win. There is a leader of the day, ghosts of earlier players, and codes to race up to four friends live. It runs in a phone browser, it is free, and it should look and feel like the real city, painted like an animated film.

**How it is made.** The game is a Unity 6 project, built for the web. A small .NET 8 server keeps the scores. One Docker container serves both.

| Folder | What is in it |
| --- | --- |
| `unity/Assets/Scripts/Sim` | the race: driving, traffic, police, the map. No Unity code, because the server runs these files too |
| `unity/Assets/Scripts/Game` | what you see and press: camera, screens, sound, sharing. `App.cs` is where it starts |
| `unity/Assets/Resources` | models, painted surfaces, sounds, shaders, fonts, and `Maps/races.json`, the list for the menu. All of it is downloaded before the game starts |
| `unity/Assets/StreamingAssets` | what the game fetches while it runs: `Maps`, one finished town for each race, and `Landmarks`, one file for each landmark |
| `server` | scores, ghosts and friend codes, all in `Program.cs` |
| `data`, `tools` | the real map of Dar, and the scripts that turn it into `Maps`, pictures, models and sounds |
| `sim-tests` | drives every race and checks the rules |

**Where to go next**

- To play it: [Play it in Unity](#play-it-in-unity)
- To put it on a server: [Put it online](#put-it-online)
- To change something: [Change things](#change-things) says which file
- To understand it: [How it works](#how-it-works)

**Before you change code**

1. In `Sim`, use only `+ - * /` and `Math.Sqrt`, `Floor`, `Min`, `Max` and `Abs` for anything that affects the race. The server must get exactly the same result as the phone. The list of rules is at the top of `World.cs`.
2. If driving, traffic, police or the map change, add 1 to `Race.Version`.
3. The files in `StreamingAssets/Maps` are made by a script and packed with gzip (`zcat` shows one). Change `tools/build-map.mjs` and run `npm run map`. For one race: `npm run map -- posta-stadium`.
4. Run `dotnet run -c Release --project sim-tests` before you push. Every line should say `ok`.
5. Keep the first download small. Something large that not every trip needs goes in `StreamingAssets`, not in `Resources`.

**State of the project.** All the code is written and compiles, and the race rules are tested. The game has been built and played in a computer browser. Still to be checked: its speed on real phones.

## Play it in Unity

1. Install [Unity Hub](https://unity.com/download) and any Unity 6 editor. In the installer, tick **Web Build Support**.
2. Clone this repo. In Unity Hub choose **Add project from disk** and pick the `unity` folder. The project was written for 6000.0; if your Unity 6 is newer, accept the upgrade.
3. Open `Assets/Scenes/Main` and press **Play**. In the Game view pick a tall shape such as 1080 x 1920.

The scene looks empty until you press Play, because the code builds the town. Phones start with less detail than a PC, and the game lowers it further by itself when it drops frames.

| Keys | |
| --- | --- |
| Up (or W) | gas |
| Down (or S, or Space) | brake; keep holding it after you stop to reverse |
| Left / Right (or A / D) | steer |
| Tap brake while turning hard | the back slides out; hold the turn to keep sliding, straighten up to come out |

Let go of the gas and the vehicle slows down by itself. On a phone, the left thumb steers and the right thumb has BRAKE and GAS.

Scores, ghosts and codes need the score server. To run it on your PC, install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and run this in the repo folder:

```
dotnet run --project server --urls http://localhost:8080
```

## Put it online

1. In Unity: **Darace > Build web game**. The result goes in the `web` folder.
2. Copy the repo folder, with `web` in it, to your server. `web` is not kept in git.
3. On the server, with Docker installed:

```
docker compose up -d --build
```

4. The game now listens on `127.0.0.1:8080`, which only the server itself can reach. Put a web server with HTTPS in front. With [Caddy](https://caddyserver.com) the whole config is:

```
play.example.com {
    reverse_proxy 127.0.0.1:8080
}
```

HTTPS matters: phones only allow sharing a picture to other apps from a secure page.

Scores are in the Docker volume `scores`. `docker compose down` keeps them, `docker compose down -v` deletes them.

## Change things

| To change | Go to |
| --- | --- |
| Names, colours, where the camera sits, number of ghosts | `unity/Assets/Scripts/Game/Config.cs`; how far the camera looks down is `CameraDown` there |
| How vehicles drive | `VehicleSpec` in `unity/Assets/Scripts/Sim/Race.cs` |
| Tyres, engine, gears, weight, suspension | `VehicleSpec` in the same place: every number is explained there. `Drive` works out the tyres and the engine, `HitTraffic` the crashes, `Tilt` how the bajaji falls over. How far the body leans on screen is `LeanBy` in `unity/Assets/Scripts/Game/RaceView.cs` |
| The turn panel and the line on the corner map | the way is worked out by `Guide` in `unity/Assets/Scripts/Sim/RoadNet.cs`, the panel is drawn by `Lead` in `Hud.cs`, the line by `ShowWay` in `RaceView.cs` |
| The look round before the start | how long: `Opening` in `Config.cs`, and `OpeningMs` in `server/Program.cs` for races with a code; the camera is `Circle` in `RaceView.cs`, the words are `Arrive` in `Hud.cs` |
| How the driver's body moves, and the gear foot | `Jiggle` in `RaceView.cs`; which parts of the rider move is worked out in `tools/models/vehicles.py`. Where the konda stands is at the end of `Jiggle` |
| How the town's cars drive | `unity/Assets/Scripts/Sim/Traffic.cs`: `Decide` picks the next street, `Build` lays the curve into it, `Pace` sets the speed and stops at lights, `Watch` keeps a gap, `Mind` lets the player through. Which streets join is `RoadNet.cs`. How far away cars appear is `Range` in `Race.cs` |
| Hills | the real heights are in `data/dar-heights.json`, downloaded by `fetch.py`. `ground` in `tools/build-map.mjs` turns them into the grid in each map and limits how steep a road gets. `World.Ground` reads it. How a climb slows you is `Climb` in `Race.cs` |
| Flyovers and bridges | `spans`, `FLOOR` (how high) and `RAMP` (how steep) in `tools/build-map.mjs`, then `npm run map`. How they are drawn is `Decks` in `MapMesh.cs` |
| Which roads have mwendokasi, and station names | `MWENDOKASI`, `PHASE4` (Bagamoyo and Ali Hassan Mwinyi Road) and `SAY` in `tools/build-map.mjs`, then `npm run map` |
| Restaurants and big companies (KFC, Marrybrown, banks, phone companies) | `KNOWN` in `tools/build-map.mjs`: the names to look for on the open map and the colour of their boards. The shops on the front of Mlimani City are `MALL`. Then `npm run map` |
| Lane counts and station names told to us by people from Dar | `TOLD` (lanes), `CALLED` (station names we are sure of) and `LIKELY` (names worked out from the order of the stations) in `tools/build-map.mjs`, then `npm run map` |
| Road works at Kimara, bridge works at Jangwani | `DUG` (from where to where), `torn` and `site` in `tools/build-map.mjs`, then `npm run map`. The machines, piers and cranes are `Site` in `KnownBuildings.cs`. When the work is finished: take the `DUG` block out, and see `OPEN_CLOSED_ROADS` in `tools/data/fetch.py` |
| Billboards, tall name signs, adverts on light poles | the pictures: `ads` in `tools/textures/build.py` (`python3 tools/textures/build.py ads` paints only those), or paint over `ads.jpg`. Where billboards and name signs stand: `boards` in `tools/build-map.mjs`, then `npm run map`. How they look: `Board`, `Advert` and `Poles` in `unity/Assets/Scripts/Sim/TownMesh.cs` |
| The Tanzanite Bridge | how high the road is: the line with `Tanzanite Bridge` in `tools/build-map.mjs`; where its five forks stand: the block after `MALL` there, then `npm run map`. What a fork looks like: `Fork` in `KnownBuildings.cs` |
| Landmarks seen from further back along the road, across open ground (Magufuli Terminal) | `SIGHT` in `tools/build-map.mjs`: the stretch of road they are seen from, then `npm run map` |
| Landmarks that only trees hide (the fish market) | `TREELESS` in `tools/build-map.mjs`: the stretch of road they are seen from, then `npm run map` |
| Landmarks that stand free up to their road (Ocean Road hospital, Aga Khan, Coco Beach, Sea Cliff, the Slipway) | `OPEN` in `tools/build-map.mjs`, then `npm run map` |
| Which stretches of Dar are downloaded besides the races | `tools/data/area.json`: points along the roads. `fetch.py` takes everything near them |
| Kivukoni, the harbour, and the bars on Coco Beach | in `tools/build-map.mjs`: `BARS` (names, places, colours), the block `the port beside Kivukoni` (sheds, cranes, boxes, ship, ferries), and `ASKED`, the parts of town where every big building with a name gets a model (`big_hotel`, `big_hospital`, `big_office`, `big_flats`, `big_shops`) and billboards are plain. Then `npm run map`. The ferry terminal and boat, fish market, State House, convention centre, Hyatt, harbour tower and bars are models (`art/landmarks`); the sheds, cranes, boxes, ship, flats and shops, and big buildings that a model would not fit, are `ShoreBuildings.cs` |
| Streets the open map calls yard lanes though everybody drives there (Kivukoni) | `STREETS` in `tools/data/fetch.py`, then run it with `SAME_WAYS=1` |
| Universities and colleges | `CAMPUS` in `tools/build-map.mjs`: name, place and kind, then `npm run map`. The gate is `Campus` in `KnownBuildings.cs`, the name you read from far is in `Known` in `TownView.cs` |
| Traffic lights | which places have them: `TOLD_LIGHTS` and the block round it in `tools/build-map.mjs`, then `npm run map`. How long green, amber and red last: `Shows` in `unity/Assets/Scripts/Sim/World.cs`. The pole and the lamp boxes are `Signal` in `Models.cs`, the burning lamp is `Lamp` in `MapMesh.cs` |
| Rivers and the bridges over them | `CROSSINGS` in `tools/build-map.mjs`, then `npm run map`; the water is `Rivers` and the rails are in `Decks` in `MapMesh.cs` |
| What a race's three roads are called in the menu | `CALL` in `tools/data/ways.mjs` |
| Speed bumps | `World.cs`, where `humps` is filled |
| Time of day | `unity/Assets/Scripts/Sim/Daylight.cs` has the colours for each hour. To look at one hour, set `Hour` in `Config.cs` |
| Vehicles | modelled in Blender: one `.glb` each in `art/vehicles` (and `_far` for far away), in parts: the body, every wheel with its middle on the axle, the bars, the rider. After changing them run `python3 tools/models/vehicles.py` (needs `pip install numpy pillow`). `LIST` there says which model is which vehicle, how large, and where its lamps are |
| Which cars the traffic has, and in what colours | how many of each: `TrafficKind` in `unity/Assets/Scripts/Sim/Race.cs`. `Also` there names other models that some of them wear; that changes only the picture |
| How wheels roll and steer | `Steer` in `RaceView.cs` for the player, `Rolled` and `Bent` in `Traffic.cs` for the traffic; the graphics chip turns them in `Turned` in `Sway.cginc` |
| What is bare metal | iron roofs and sheets: `sheets` in `tools/textures/build.py` (`python3 tools/textures/build.py iron` paints only those). Plain coloured things (rails, poles, lamp posts): a colour whose last two digits are `00` to `0F` is metal, and the last digit is its roughness, as in `Steel` in `Models.cs`. Vehicles: it comes with the model. How metal mirrors the sky is `Light` in `Darace.cginc` |
| Landmarks and mwendokasi stations | `unity/Assets/Scripts/Sim/Landmarks.cs`. The towers at Posta, SGR and TAZARA stations, the towers of the bridge, bus terminal, airport, petrol stations, mosques and churches: `KnownBuildings.cs` next to it. Where they stand: `LAND` in `tools/build-map.mjs`; their names on screen: `Known` in `TownView.cs` |
| The rich detail where races start: which streets have it and how far it reaches | `Streets` in `unity/Assets/Scripts/Sim/StreetKit.cs`. What a shop puts outside is `Goods`, washing, dishes, coolers and cables are `Above`, posters and sellers are `Outside`. The handcart is `Cart`, the food stall `Food`; `Open` decides where they stand. How near it is built, and how much less phones get, is `fine` in `TownView.cs` and `Light` in `StreetKit.cs` |
| The painted shop signs, shop insides, cloth, posters and wall stains of those streets | `street` in `tools/textures/build.py` (`python3 tools/textures/build.py street` paints only those) |
| The painted trial street in Kariakoo (small houses with their own shape, roof and colour, low warm sun, blue shadows, dark road) | `unity/Assets/Scripts/Sim/Painted.cs`: `Trip` and the circle after it say where, `Houses` which house stands on which plan and how high it is, `Raise` its walls and roof, `Dress` its balconies, sills, tanks and yards; `On = false` brings the old look back. The pictures ending in `2` come from `python3 tools/textures/painted.py`, its light is `Paint` in `Daylight.cs` |
| The houses and towers modelled in Blender, round Posta and in Kariakoo on every trip | where they stand: the circles in `Parts` in `Painted.cs`, how a building gets one: `PickHigh` in `Houses.cs` and `Row` in `Painted.cs`. The models are `art/houses`; after changing them run `python3 tools/models/houses.py` (needs `pip install numpy pillow`), which writes `houses` and `houses_far` in `Models` and their pictures in `Surfaces`. `unity/Assets/Scripts/Sim/Houses.cs`: `Suits` says which house stands on a building of how many floors, `Kits` what each may be painted with and how solid it is for what hides behind it. From how near the full houses are built is `Model` in `TownView.cs`. `Kits = false` in `Painted.cs` brings the coded houses back |
| The stations and stops modelled in Blender: mwendokasi stations, daladala stops, the old Central Railway Station, SGR, TAZARA, Magufuli and Mwenge | the models are `art/stations`; after changing them run `python3 tools/models/stations.py`, which writes `stations` and `stations_far` in `Models` and their pictures in `Surfaces`. How they are put together and where names and waiting people go: `unity/Assets/Scripts/Sim/Stations.cs`; `On = false` there brings the coded ones back. The words on the big buildings are `say` in `tools/build-map.mjs` |
| The landmarks modelled in Blender (Askari Monument, Clock Tower, churches, Kariakoo Market, the towers at Posta, the Old Boma, City Hall, the old post office, the Zanzibar ferry, stadium, airport, Mlimani City, State House, the ferry and so on), and the petrol stations | the models are `art/landmarks`; after changing them run `python3 tools/models/landmarks.py`, which writes one file for each in `StreamingAssets/Landmarks`, and `landmarks_far` in `Models`. From how far they are fetched is `Ahead` in `TownView.cs`, how is `Packs.cs`. Which stands where, and how large it is stored: `Kinds` in `unity/Assets/Scripts/Sim/Stations.cs`. The colours of the petrol companies are `Brand` there. The names on them, measured on the model: `FRONT` in `tools/build-map.mjs`, then `npm run map` |
| Hospitals, hotels and office towers with a name on the map, and the villas of Masaki, Oyster Bay and Mikocheni | four shared models (`Clinic`, `Hotel`, `OfficeTower`, `Villa` in `art/landmarks`), stretched to the plan and the real height. Which building gets one is `Named` in `unity/Assets/Scripts/Sim/Stations.cs`, how much it may be stretched is `Fits` there |
| Where daladala stops stand, and which have a shelter | `waits` in `tools/build-map.mjs`, then `npm run map`. What of them is solid is in `Posts` in `World.cs`, so add 1 to `Race.Version` |
| Doors, steps, sign boards, window frames and porches beside the road | `Front` in `unity/Assets/Scripts/Sim/TownMesh.cs` |
| Which races there are, and where they start | `races` in `tools/data/ways.mjs`: one line for each, with its part of town (`area`). Then `npm run ways` finds the three roads and `npm run map` builds the towns. Only a race that leaves the downloaded stretches needs `area.json` and `fetch.py` first (see the last line of this table). The order in the list is the number of the race on the score server |
| Trees, stalls, boats, cones | `unity/Assets/Scripts/Sim/Models.cs` |
| The people who walk in the street: where they go, how they step aside, what hitting one costs | `unity/Assets/Scripts/Sim/Walkers.cs`: `HelpSeconds` is how long you stop, `Knock` the speed from which it counts, `Where` how they walk, `MindPeople` and `Crawl` how cars mind them |
| How many people a street has | `crowd` in `tools/build-map.mjs`: `HEARD` for one place, `PACKED` for the full streets of Kariakoo. Then `npm run map` |
| The people: walkers, sellers, traffic police | modelled in Blender: one `.glb` each in `art/people`, with four versions in it, and the pictures of the same people in other clothes (`Name-1.jpg`). Change those, then `python3 tools/models/people.py` (needs `pip install numpy pillow`). Who is who, and which clothes there are: `WEARS` there and `Shapes` in `unity/Assets/Scripts/Sim/Passers.cs`, in the same order |
| How the walking people are drawn, and from how far they get simpler | `unity/Assets/Scripts/Game/Crowd.cs`; how arms, legs and skirts swing is `Walk` in `People.shader` |
| Who stands at stalls, doors and stations | `Anyone` in `unity/Assets/Scripts/Sim/Passers.cs`. The rider, the bajaji's driver and the konda in the door belong to the vehicles, in `art/vehicles` |
| Walls, roofs, balconies, wires, awnings | `unity/Assets/Scripts/Sim/TownMesh.cs` |
| Painted surfaces: road, paving, grass, earth, walls, roofs, shop signs, leaves, flowers | pictures in `unity/Assets/Resources/Surfaces`, painted by `python3 tools/textures/build.py` (needs `pip install numpy pillow`) |
| How rich the colours are, how leaves glow | `Film` in `Darace.cginc` and `Leaves.shader` in `unity/Assets/Resources/Shaders` |
| Colour grading: the tint of dark and light parts, saturation and contrast at each hour | `Grades` in `unity/Assets/Scripts/Sim/Daylight.cs` |
| Which extras a computer, a phone and a slow phone get (glow, light shafts, mirrors, grass, depth in walls) | `Effects.cs` in `unity/Assets/Scripts/Game`; when they are dropped: `Watch` in `TownView.cs`. The player switches them with "Rich look" in the menu |
| Glow (bloom) and shafts of sunlight | `Lens.cs` and `Lens.shader`; how strong: `Shafts` and `Corners` in `Config.cs`. What glows: `Shining` and `Finish` in `Darace.cginc` |
| Light you see in the air under street lamps and before headlights | `Cone` and `Air` in `unity/Assets/Scripts/Sim/MapMesh.cs`, `Shaft.shader` |
| Mirrors in the sea, rivers and puddles | `Mirror.cs` draws the town upside down, `Water` in `Darace.cginc` shows it. Where puddles are: `Pools` in `MapMesh.cs` |
| Grass and weeds that move in the wind | `Grass.cs` says where and how far, `Grass.shader` grows them |
| Depth of walls, tiles and roads | `python3 tools/textures/build.py relief` writes the heights into the last part of the `_m` pictures and prints the numbers for `Relief` in `Art.cs` |
| What roofs are made of, bushes, hedges and flowers by the walls | `RoofOf` and `Garden` in `unity/Assets/Scripts/Sim/TownMesh.cs` |
| The rows of buildings behind the front one | `placeBack` in `tools/build-map.mjs`, then `npm run map` |
| Driving beside the road: how far, how soft the edge is, how much grass slows you | `KeepOnRoad`, `Ease` and `Ground` in `unity/Assets/Scripts/Sim/Race.cs`; how far at most is `Verge` in `World.cs`. The solid edges of flyovers are `Parapet` |
| What stops you beside the road: trees, poles, stalls, columns | `Posts` in `unity/Assets/Scripts/Sim/World.cs` |
| Street sound: how loud, how often, from how far | `unity/Assets/Scripts/Game/Street.cs`: `Traffic` engines going past, `Horns`, `Mosque`, and `Listen` for shop music and people. The quiet time between two calls to prayer is `PrayerGap` in `Config.cs` |
| The songs and the recordings | `tools/sounds/build.py` (needs `pip install numpy scipy` and ffmpeg). The songs are written there as notes. |
| What is left out because buildings stand before it | `unity/Assets/Scripts/Game/Cover.cs` says when and what (`On = false` draws everything, to compare); how it is worked out is `unity/Assets/Scripts/Sim/Skyline.cs`. How big the squares of the town are: `Near` and `Block` in `TownMesh.cs` |
| Shadow distance, how far you see | `unity/Assets/Scripts/Game/Config.cs`, and the shaders in `unity/Assets/Resources/Shaders` |
| The loading page: the bar, how long it waits before it asks again, what it says when the connection fails | `unity/Assets/WebGLTemplates/Darace/index.html`: `PATIENCE`, `TRIES` and `steady` |
| How small or how fast the game's code is made | `Settings` in `unity/Assets/Editor/DaraceBuild.cs` |
| How sharp pictures are on the web, and so the download size | `ForPhones` in `unity/Assets/Editor/DaraceBuild.cs` |
| Soft dark edges where things meet the ground | how dark and how wide: `Planted` (buildings) and `Contact` in `unity/Assets/Scripts/Sim/TownMesh.cs`, `Edge` in `Models.cs` (poles, trees, stalls, people). The foot of a wall and the shade under a roof are `Row` in `Raise` in `TownMesh.cs` |
| Shade of the clouds | how large and which way the wind blows: `CloudWide` and `Wind` in `unity/Assets/Scripts/Game/Config.cs`; how many and how dark: `CloudPicture` and `Clouds` in `Daylight.cs` |
| Buttons, logo, signs | replace a PNG in `unity/Assets/Resources/Sprites`, keeping its name and size. To redraw them all: `tools/sprites/draw.js`, then `npm install` and `npm run sprites` |
| Traffic police: how far they see, where they look, what they stop you for | `Look`, `Sees` and `Police` in `unity/Assets/Scripts/Sim/Race.cs` |
| Potholes, where police stand, which landmarks stand where | `tools/build-map.mjs`, then `npm run map` |
| Real roads, lanes, buildings, names, coast | downloaded into `data` by `python3 tools/data/fetch.py <empty folder>` (needs `pip install duckdb shapely rasterio pyproj`), then `npm run map` |

After changing how vehicles drive, or the map, add 1 to `Race.Version`, rebuild the web game **and** restart the server. Old times then stop counting, because they were set on a different town.

## How it works

- `unity/Assets/Scripts/Sim` is the race itself: plain C# with no Unity in it. The game and the server run the same files.
- A phone sends its button presses, not its time. The server drives the race again and works out the time, so typed-in times are refused. It does a few at a time (`Referee` in `server/Program.cs`): empty races are refused without driving them, one address never gets every place, and an address that keeps sending races that fail queues behind everybody else.
- The race keeps real time, also when a phone draws only a few pictures a second. If a player who is alone goes to another browser tab, the race waits; with friends it goes on without them.
- What you hear of the town comes from its place: the nearest engines and horns, shops with a loudspeaker, people where shops and stops are, and now and then the call to prayer from a mosque you pass. Shops turn their music down while it lasts and shut at night. The sounds only follow the race and never change it. They add about 0.65 MB to the download.
- The game starts with only what every trip needs. Then it fetches the town of your trip, shows the menu, and gets the rest while you look or drive: landmarks 220 metres before they are drawn in full, each in its light version until its file is here, and traffic, sounds and far houses a little in each picture.
- When the connection drops or goes silent for 20 seconds, the loading page and the game ask again by themselves, and say so.
- The picture you share shows the road you really drove.
- A race can last 20 minutes (`MaxTicks` in `Race.cs`). The game warns two minutes before and then ends it, because the server drives every race again and takes nothing longer.
- `tools/data/ways.mjs` searches the road network for three ways between the two places and times them. The game suggests one that is clearly slower than the quickest: the middle one, or the last when the middle one is less than 8% slower (`Suggested` in `World.cs`).
- Each race has its own town, 700 metres round its three roads, so a phone fetches one (0.1 to 0.5 MB) and not all nineteen. The score server loads them all.
- A race opens with 10 seconds at the starting point: the camera circles the vehicle and the screen names the place, the street and the nearest landmark, then 3, 2, 1. It comes closer where buildings stand close. Playing alone you can skip to the countdown.
- You pick one of the three roads. A turn panel at the top and a line on the corner map show the way; nothing is drawn on the road. Turn off it and they lead you back, or on by a better street. Signs over landmarks and parts of town can be read from 300 metres.
- The ground has the real hills of Dar: Morogoro Road climbs from Ubungo to Kibo and Baruti, drops to Bucha and climbs again to Kimara Korogwe. Going up costs speed, going down gives it. Everything stands on the same ground (`World.Ground`), so a road cannot be higher or lower than the land beside it, also in a bend.
- The mwendokasi lanes are light grey concrete slabs with a joint every five metres (`Concrete` and `Markings` in `MapMesh.cs`); the other roads are tarmac.
- Flyovers have a road on top and a road below, and you can drive both. At Ubungo, Morogoro Road goes over the junction on one level, another road goes over it on a second, and the slip roads stay on the ground. A vehicle knows which level it is on (`Race.Level`, which never changes in a step, also in a bend or where ramps part), and traffic, police and kerbs on another level do not touch it.
- You can leave the road over the kerb, with a bump, and drive on the paving, grass and earth: to cut a corner, or to pass traffic. It is looser, bumpier and somewhat slower than tarmac. For five metres nothing holds you. After that the ground gets softer and turns you back, and the last metre before a wall does the same, so there is no invisible wall. Trees, poles and stalls are solid. Flyovers and ramps keep a solid edge. Caught between walls for six seconds, you are put back on the road close by. Leaves and umbrellas between the camera and the vehicle become see-through (`Window` in `Darace.cginc`).
- Behind the front row of buildings stand a second and a third, as dense as the city is. They have walls and a roof and nothing else, so they cost little to draw. The few that stand near a road are solid, like the front row.
- The town's cars steer with their front wheels, and the back wheels roll after them, so they never slide or turn on the spot. They slow down for a corner, swing out before a tight one, keep a gap, stop at red lights and wait at the side of their lane. When you come to a junction, whoever would hit you brakes late and lets you pass closely, or hurries out of your way.
- Cars too far away to be seen are moved on only every eighth step (`Rest` in `Traffic.cs`). That is most of the work of a race, for the phone and for the server.
- People walk along the streets, cross them and stand about, and each street has its own number of them. Where somebody is follows from the clock and the map alone, so every player meets the same people and the score server too. They step aside when they see you in time. Below 11 km/h you push gently through; faster, the person falls, you stop, and help them up for 4 seconds (`HitPeople` in `Walkers.cs`). There is no blood and there are no children. Cars creep where the street is full and stop for whoever crosses, but nobody waits for ever.
- One mesh holds 24 walking people, and the graphics chip swings their limbs. Beyond a few metres they get simpler, four steps in all (3,400, 1,200, 300 and 140 triangles), and people behind a building are not drawn. Eleven shapes in different clothes make the 24. They share one picture, `people.jpg`, and a small one for far away, `peoplefar.jpg`.
- What stands behind buildings is not drawn (occlusion culling). Unity's own way needs a town that is finished in the editor, so the game does it itself: after every 1.2 metres it looks along 4096 lines round the camera, notes how high the buildings reach on each, and leaves out the parts of the town, and the cars, that lie lower and further away. If the shadow of something hidden can still be seen, only the shadow is drawn. The race knows nothing of it.
- Cars drive from street to street and come into view far away. Beyond about 60 metres they use a light shape of about 250 triangles with a small picture of its own (`_far` in `Resources/Models`), whose wheels do not turn, so that phones keep up.
- A vehicle is one mesh, drawn in one go. Every point knows its wheel, so the graphics chip rolls and steers the wheels; the body leans on its springs above them. Turning wheels change only the picture, never the race.
- Traffic police look up the road, down the road, and away for a while. Going the wrong way, using the mwendokasi lane, speeding past them or hitting a car costs a 3 second stop, but only if they see it. Buildings, buses and trucks hide you.
- Driving is worked out from the tyres. The front and back wheels each have the grip that their share of the weight gives them, and they spend it on turning, braking and pulling away. Brake hard in a corner and it runs wide or the back comes round. The weight moves over late in a daladala and at once on a bodaboda. Bumps and the sand at the road's edge cost grip.
- The engines have real gears: strong and short at first, long and weak at the top, with a gap in the pull at each change. The wind holds you back at speed, less behind a bus or a truck.
- In a crash, weight decides. A daladala shoves a car aside, a car hit off centre spins, and a light bodaboda bounces off and loses most of its speed, but the rider stays on. A bajaji held too long in a hard turn lifts a wheel, then falls over. People help it up and point it along the street, which costs a few seconds.
- The numbers are livelier than real life (about one and a half times the grip and pull), because the town is drawn at half size.
- The extras of the picture come in three steps. A computer gets all of them. A phone gets the glow, light shafts, water mirrors at a quarter of the size and grass close by. If it stays below 40 pictures a second they are dropped one step at a time, before anything else is. They change only the picture, never the race.
- The glow needs no costlier kind of picture: every shader writes in the last part of its colour (alpha) how much it shines, and `Lens.shader` spreads only that. A new shader must write 1 there where nothing shines.
- Only one level of water can be mirrored at a time: on a computer the nearest puddle ahead, else a river within 90 metres, else the sea within 320. Elsewhere water mirrors the sky. What lies flat on the ground is left out of the mirror (`Mirror.Hidden`), or it would cover it.
- Grass is one small patch drawn hundreds of times in a few draws. The graphics chip works out every tuft from the place where it stands, so nothing is stored. `GrassBlades.mat` is there so that Unity keeps this kind of shader in the build.
- By day the light never stands higher than 44 degrees, although the real sun does, so there is always a soft shadow beside things.
- Walls, poles, trees and stalls have a soft dark edge where they meet the ground (`Contact.shader`), and it is darker under flyovers. Shade of clouds slides over the town by day. It follows the clock, so everyone in a live race drives through the same shade. Both change only the picture.
- The sky follows the real clock in Dar, so everyone in a live race sees the same sun, sunset or night. After dark the windows, shops, street lamps and headlights come on. It changes only the picture, never the race.
- On the map screen, each person counts once for each road they finished on.
- At Posta and Kariakoo, where many trips start or end, the streets have far more detail: goods outside the shops, washing on balconies, dishes, cables, stains. It is picture only: it stays within 0.9 m of a wall, above your head, or too far from the road to reach, so it can never stop a vehicle and the server does not need it. It is built in small squares only close to you, so slow phones get less.
- The camera rides behind and well above the vehicle and looks down on it, so that roofs and yards are seen. Trees and people are built only when you come near them, to keep phones fast.
- `art/topdown` holds the first, top-down drawings of the vehicles and town. The game no longer loads them; use them for posters and posts.
- Ghosts are the real drives of earlier players. A race loads up to 60; the server allows 200. Only the nearest six carry a name (`Names` in `RaceView.cs`), and they fade when they stand between the camera and you.
- In a code race (up to four people), whoever falls too far behind the group is out. The next race with the same code can start when nobody is driving any more, and the lobby shows who still is.

Checks: `dotnet run -c Release --project sim-tests` drives every race with every vehicle.

## What is real and what is not yet

Real, from the open map of Dar: the roads and street names, where the mwendokasi lanes and stations are, the outlines and names of the buildings, the coastline, and the trees. The number of lanes is real where someone has mapped it (898 stretches of road, among them Morogoro Road with three each way from Ubungo to Baruti and on to Mbezi). Elsewhere it follows the kind of road: two each way on divided roads, one each way on streets.

How wide the roads are: real sizes, not halved, like the vehicles. All numbers are at the top of `tools/build-map.mjs`.

| Part | Width | Where it comes from |
|---|---|---|
| Lane on a main road | 3.5 m | [TANROADS' design of December 2023](https://www.eib.org/attachments/registers/250703257.pdf), section 2.11, for Ali Hassan Mwinyi, Bagamoyo and Sam Nujoma Road, as built and as planned; [a survey of 2025](https://openjicareport.jica.go.jp/pdf/12393757_01.pdf) calls it Tanzania's standard, so the other main roads have it too |
| Mwendokasi lane, and the gap beside it | 3.5 m, 0.5 m | the same design |
| Middle of a divided road | the real distance on the open map, but 1.4 m at least and 5 m at most, more where bus lanes run in it | the most is ours: Sam Nujoma Road really has 19 m, for which there is no room when distances are halved |
| Paving to walk on | about 2 m | the same design: 2.0 m on Ali Hassan Mwinyi past Selander and on Sam Nujoma Road, 1.5 to 3.0 m elsewhere |
| Side streets | 6.4 to 7.8 m, as measured | mappers wrote the width of a third of the streets on OpenStreetMap (`tools/data/widths.py`). Many are really 3 to 6 m wide; those are drawn 6.4 m (`PASS`), or two daladalas could not pass each other; more than 7.8 m is read as fence to fence |
| Side streets nobody measured | 6.4 m | estimate: half of those that were measured are 5 to 6 m or less, so the same least width |
| Slip roads with one lane, station platforms, the strip at the kerb | 6.4 m, up to 3.4 m, 0.4 m | estimates |

Building heights: the real floor count where the map has one, otherwise measured from satellites by Google's Open Buildings, so roughly right.

Ground heights: real, measured by satellite (Copernicus), every 32 metres in the game and smoothed. Heights are full size but distances are half, so hills are about twice as steep as in life, up to about 9%. How high flyovers stand is our own number; which roads cross over which is from the map.

Told by the owner of the game, who drives there: Morogoro Road has two lanes each way from Magomeni to Ubungo and three from the Ubungo flyover on, and Kilwa Road at Kurasini has a third lane for turning (`TOLD` in `tools/build-map.mjs`).

Mwendokasi: the lanes run without gaps on the roads where they are open or nearly finished: Morogoro, Kawawa, Msimbazi, Kilwa, Chang'ombe, Nyerere, Uhuru and in town. On Morogoro Road they go on past Kimara Mwisho to Mbezi, but the stations stop at Kimara Mwisho. At Jangwani the old Morogoro Road is closed while the new bridge is built, so everybody takes the C-shaped road round it: cars on the outside, buses in the middle, and concrete blocks between them (to change that, see `OPEN_CLOSED_ROADS` in `tools/data/fetch.py`). On Ali Hassan Mwinyi and Bagamoyo Road (phase 4) they were still being built in October 2026, when TANROADS put the part up to Mwenge at 65%; the game draws them as if finished, with buses, by [TANROADS' design](https://www.eib.org/attachments/registers/250703257.pdf): two lanes for cars and one bus lane each way. Stations stand there only at bus stops that the open map names, so there are fewer than planned. Sam Nujoma Road is part of phase 4 too, but has none in the game yet. Mandela Road is only planned, so it has none. Stations stand in the middle; some are added where the map has none, named after the nearest bus stop. Some names on Kilwa Road follow the order of the stations and are not confirmed.

Between Kimara Mwisho and Stop Over the lanes to town are being rebuilt, so traffic to town drives on the bus lane beside them. The owner told us this; where exactly the works begin and end is our estimate.

Traffic lights stand where OpenStreetMap has them (23 December 2026), and nowhere else, except on Kilwa Road: there TANROADS said in September 2024 that the mwendokasi has them at the junctions and at both ends of each station, where people cross, and the open map does not show them yet. How long they stay red is ours.

Universities and colleges stand where the open map has them. Their gates are made up. Petrol stations, malls, supermarkets and restaurant chains near the road have a tall sign with their real name. Where the billboards stand is made up, and so is everything they advertise, except this game: no real company is shown.

Rivers run where the open map has them. Bridges over them rise a little more than in life, so that you see the water. The piers, cranes and machines on the building sites are made up.

The Tanzanite Bridge stands where the open map has it. Its five forks, their cables and the four lanes follow written descriptions; how high it is, how far apart the forks stand (evenly here) and where the blue gem hangs are ours. The Ocean Road hospital of 1897 (white, verandas, two water towers with a star on top) follows a description too. The Aga Khan Hospital, the Hotel Sea Cliff, the Slipway and the huts at Coco Beach stand in the right place, but their look is a likeness from memory. Small houses between these and their road are left out, so that you see them.

Kivukoni: the streets round the ferry, the fish market and the harbour are on the open map, but marked as yard lanes, which the game leaves out elsewhere; here they are streets (`STREETS` in `tools/data/fetch.py`). The road along the sea past the State House is closed to the public, so it is closed in the game. The harbour has its real sheds, but no road, because only its lorries drive there; the cranes, boxes, ship and boats stand where they look right. The ferry terminal, the boat, the fish market, the State House, the convention centre, the Hyatt Regency and the harbour tower stand in the right place; their look is a likeness, and the ferry terminal and the plan of the fish market are guesses. The low buildings between the Hyatt and its street, and between the airport and its road, are left out so that you see them; the airport is turned to face the road.

The bars along Coco Beach and Masaki (`BARS` in `tools/build-map.mjs`) have their real names and stand where open data or their own address puts them; their huts are all of one made-up kind. Sources differ about where George & Dragon is. Big buildings with a name on the open map are shaped from their real plan and height, in one of five plain kinds (hospital, hotel, office, flats, shops), so only size, place and name are real. Billboards in these parts of town are empty on purpose (the owner asked for that).

Restaurants, banks and other companies stand where the open map has them, with their name in plain letters and their colour. No logos are used. Which shops are on the front of Mlimani City is real; their order there is ours.

How many people walk in a street: nobody has published a count street by street, for any part of Dar. That Kariakoo is the fullest is certain: its market corporation speaks of more than 200,000 visitors a day ([TRT Afrika](https://trtafrika.com/english/article/13305704)), and news reports and studies name the streets where cars and people fight for room, among them Congo, Nyamwezi, Sikukuu, Mchikichi and Aggrey ([The Citizen](https://www.thecitizen.co.tz/tanzania/news/national/why-kariakoo-is-a-dangerous-trap-5429522), [a survey of 2019](https://www.scirp.org/journal/paperinformation?paperid=128032)). The number itself, 170 people on 100 metres there, is our estimate and likely still below the real rush, to spare phones. Everywhere else the order comes from the open map, by how many shops, malls, offices and bus stops are near, and the scale is ours: about 36 at Posta, Mwenge and Manzese, 34 at Ubungo, 30 at Mlimani City, 3 to 5 on a quiet road. Where the map shows few shops at a place known to be busy, we set the number by hand (`HEARD`). The crowd is the same at every hour.

Daladala stops stand on the kerb where the open map has a bus stop, with its name. Which of them really have a shelter is not known: they get one where there is room, and only a sign elsewhere. The shape of the shelter is a guess.

The mwendokasi stations, the old Central Railway Station, SGR, TAZARA, Magufuli and Mwenge are modelled after photos of their fronts. Their backs are guesses, the parts of Magufuli stand closer together than in life, trees and houses between it and Morogoro Road are left out so that you see it, and the mwendokasi stations are narrower, to fit between the lanes.

Not real: how each building looks. The houses and towers round Posta and in Kariakoo are made-up kinds (thirteen of the sixteen in `art/houses`), stretched to the real plans and heights, most with made-up shop names. At Posta the Old Boma, City Hall, the old post office, Atiman House, RITA Tower, Johari Rotana, Harbour View, the Zanzibar ferry hall, NBC House and the New Africa Hotel are modelled after photos of their fronts; their backs are guesses, the names on them are plain boards of ours, and small houses that hid some of them are left out. The villas by the sea are one made-up kind. In the back rows, about half of the houses are made up to fill free ground, and so are many street trees. Most shop signs, stalls, boats, potholes, puddles, speed bumps and police spots are made up. The sun is where it really is at that minute; clouds and moon are not. The call to prayer was recorded in Dar es Salaam, but in the game you hear it at any hour; the voices of people were recorded in Nairobi. Which shops play music is made up. The names on petrol stations, shops, mosques and churches are real where the open map has them; the other shop signs are painted. Landmarks stand in the right place and are modelled by hand from memory, written descriptions and a look at them from above, so they are likenesses, not copies. Streets cover the main roads and what is close to them, not every street in Dar.

Distances are drawn at half size so that a race stays short, but vehicles and lanes are full size. So buildings shrink, and some small ones are left out where there is no room.

## Credits

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) and [Overture Maps Foundation](https://overturemaps.org), under the ODbL. Building heights: Google [Open Buildings 2.5D Temporal](https://sites.research.google/gr/open-buildings/temporal), CC BY 4.0, made from Copernicus Sentinel data. Ground heights: Copernicus DEM GLO-30, © DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA. Names of shops, petrol stations and places of worship: [Overture Places](https://docs.overturemaps.org/attribution/), CDLA Permissive 2.0. Mwendokasi lanes by way of [Dar-BRT-Project-Qgis](https://github.com/Heed725/Dar-BRT-Project-Qgis). Keep this credit wherever the game is shown.

The soldier on the Askari Monument is a free model from [mint.gg](https://mint.gg/free-3d-models), CC0, with fewer triangles. The vehicles are our own models, with made-up number plates and no maker's name.

The sky is a photo by [Poly Haven](https://polyhaven.com), CC0. All other surfaces are painted by our own script.

Street sounds, cut and cleaned by our own script: the call to prayer is from [Early morning from the roof of CEFA, Mikocheni B, Dar es Salaam](https://archive.org/details/aporee_35648_40922) by diane.barbe94, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). The voices of people are from [Traders and Matatus, Nairobi](https://archive.org/details/aporee_22440_26035) by radio continental drift, [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/), and so is our cut of it, `market.bytes`. The hum of the city is from [near Luwum Street, Kampala](https://archive.org/details/aporee_19557_22714), public domain. The songs, engines and horns are our own.

Fonts: Bungee and Barlow Condensed, under the SIL Open Font License (texts are next to the fonts).
