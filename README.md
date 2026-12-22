# Do You Know Dar?

A free racing game on the real streets of Dar es Salaam, played in a phone browser. Pick a daladala, bodaboda or bajaji, get from A to B, and arrive first. The game suggests one road. It is not the fastest one.

Powered by Hareha Labs.

## Play it in Unity

1. Install [Unity Hub](https://unity.com/download) and any Unity 6 editor. In the installer, tick **Web Build Support**.
2. Clone this repo. In Unity Hub choose **Add project from disk** and pick the `unity` folder. The project was written for 6000.0; if your Unity 6 is newer, accept the upgrade.
3. Open `Assets/Scenes/Main` and press **Play**. In the Game view pick a tall shape such as 1080 x 1920.

The scene looks empty until you press Play, because the code builds the town. On slower phones the game draws fewer shadows and less detail by itself when it drops frames.

| Keys | |
| --- | --- |
| Left / Right (or A / D) | steer |
| Down (or S) | brake |

The vehicle accelerates by itself. On a phone, hold the buttons on screen.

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
| Names, colours, where the camera sits, number of ghosts | `unity/Assets/Scripts/Game/Config.cs` |
| How vehicles drive | `VehicleSpec` in `unity/Assets/Scripts/Sim/Race.cs` |
| Vehicles | `unity/Assets/Resources/Models`: a shape (`.bytes`) and two pictures each. To swap one, change its line in `tools/models/build.mjs`, then `npm install` and `npm run models` |
| Landmarks and mwendokasi stations | `unity/Assets/Scripts/Sim/Landmarks.cs` |
| Trees, stalls, boats, cones | `unity/Assets/Scripts/Sim/Models.cs` |
| People: clothes, poses, faces | `unity/Assets/Scripts/Sim/People.cs` |
| Walls, roofs, balconies, wires, awnings | `unity/Assets/Scripts/Sim/TownMesh.cs` |
| Photo surfaces: road, soil, walls, shop signs, leaves, sky | pictures in `unity/Assets/Resources/Surfaces`. To make them again from the scans: `python3 tools/textures/build.py <folder>` |
| Sun, haze, shadow distance | `unity/Assets/Scripts/Game/Config.cs`, and the shaders in `unity/Assets/Resources/Shaders` |
| Buttons, logo, signs | replace a PNG in `unity/Assets/Resources/Sprites`, keeping its name and size. To redraw them all: `tools/sprites/draw.js`, then `npm install` and `npm run sprites` |
| Races, potholes, police, which landmarks stand where | `tools/build-map.mjs`, then `npm run map` |
| Real roads, lanes, buildings, names, coast | downloaded into `data` by `python3 tools/data/fetch.py <empty folder>` (needs `pip install duckdb shapely`), then `npm run map` |

After changing how vehicles drive, or the map, add 1 to `Race.Version`, rebuild the web game **and** restart the server. Old times then stop counting, because they were set on a different town.

## How it works

- `unity/Assets/Scripts/Sim` is the race itself: plain C# with no Unity in it. The game and the server run the same files.
- A phone sends its button presses, not its time. The server drives the race again and works out the time, so typed-in times are refused.
- `tools/build-map.mjs` searches the road network for three ways between the two places, times them, and suggests the middle one.
- On the map screen, each person counts once for each road they finished on.
- The camera rides low behind the vehicle. Trees and people are built only when you come near them, to keep phones fast.
- `art/topdown` holds the first, top-down drawings of the vehicles and town. The game no longer loads them; use them for posters and posts.
- Ghosts are the real drives of earlier players. A race loads up to 60; the server allows 200.
- In a code race (up to four people), whoever falls too far behind the group is out.

Checks: `dotnet run -c Release --project sim-tests` drives every race with every vehicle.

## What is real and what is not yet

Real, from the open map of Dar: the roads and street names, where the mwendokasi lanes and stations are, the outlines and names of the buildings, the coastline, and the trees. The number of lanes is real where someone has mapped it (250 stretches of road). Elsewhere it follows the kind of road: two each way on divided roads, one each way on streets.

Not real: how each building looks, and its height where the map does not say (tall buildings mostly have a real floor count). Shop signs, stalls, boats, potholes and police spots are made up. Landmarks stand in the right place and are modelled by hand from memory, so they are likenesses, not copies. Streets cover the main roads and what is close to them, not every street in Dar.

Distances are drawn at half size so that a race takes about four minutes, but vehicles and lanes are full size. So buildings shrink, and some small ones are left out where there is no room.

## Credits

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) and [Overture Maps Foundation](https://overturemaps.org), under the ODbL. Mwendokasi lanes by way of [Dar-BRT-Project-Qgis](https://github.com/Heed725/Dar-BRT-Project-Qgis). Keep this credit wherever the game is shown.

Vehicles, and the soldier on the Askari Monument, are free models from [mint.gg](https://mint.gg/free-3d-models), CC0, with fewer triangles and some new colours.

Surfaces and sky are made from photo scans by [ambientCG](https://ambientcg.com) and [Poly Haven](https://polyhaven.com), both CC0.

Fonts: Bungee and Barlow Condensed, under the SIL Open Font License (texts are next to the fonts).
