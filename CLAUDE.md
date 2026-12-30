# Do You Know Dar?

Start with the "Start here" section of @README.md. It explains the project, the folders and the rules for changing code.

- The race code in `unity/Assets/Scripts/Sim` runs in the game and on the score server, and both must get the same result. Keep Unity code, `Math.Sin`, clocks and `System.Random` out of anything that affects a race.
- After changing driving, traffic, police or the map: add 1 to `Race.Version` and run `dotnet run -c Release --project sim-tests`.
- `unity/Assets/StreamingAssets/Maps` is generated: one town for each race, packed with gzip. The first download must stay small: large things that not every trip needs go in `StreamingAssets` (fetched by `Packs.cs`), not in `Resources`. Change `tools/build-map.mjs`, then `npm run map`. The game loads only the race being driven; the server loads all.
- Races are trips of 3 to 5 minutes between two landmarks that everybody knows (the user's decision: many short ones, no long ones). To add one: a line in `races` in `tools/data/ways.mjs`, `npm run ways`, `npm run map`. Every race starts right beside its landmark, with open space around it. People know a road by its buildings, so real buildings along the road matter more than new effects.
- Everything on screen is built in code when you press Play. `Assets/Scenes/Main` is meant to look empty.
- The player can drive over the kerb onto paving, grass and earth, as a shortcut. It is held back softly, never by an invisible wall (`KeepOnRoad` in `Race.cs`); only flyovers have a solid edge. Anything new that stands beside the road and looks solid goes in `Posts` in `World.cs`. Buildings in the back rows (`Behind`) are only looked at, except the few near a road: keep them cheap.
- The ground has hills and roads cross on two levels. Height is `World.Ground(x, y)` plus the lift of the road you are on (`Race.Level`). Never place anything at height 0 or compare only x and y.
- Every new file under `unity/Assets` needs its `.meta` file.
- The look: a warm, painted, animated-film style (rich greens, leafy trees, soft long shadows), but always the real Dar: its buildings, iron roofs, shops and red earth. Never blocky toy shapes.
- People in the street can be hit, so everybody in `Race.Walkers` must be drawn, on slow phones too. Save triangles, never people. All grown up, no blood.
- Effects (glow, shafts, mirrors, grass) belong in the steps of `Effects.cs`, so that phones can do without them. A shader writes 1 as the last part of its colour unless the thing shines, or it will glow.
