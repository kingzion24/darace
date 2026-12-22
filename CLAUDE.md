# Do You Know Dar?

Start with the "Start here" section of @README.md. It explains the project, the folders and the rules for changing code.

- The race code in `unity/Assets/Scripts/Sim` runs in the game and on the score server, and both must get the same result. Keep Unity code, `Math.Sin`, clocks and `System.Random` out of anything that affects a race.
- After changing driving, traffic, police or the map: add 1 to `Race.Version` and run `dotnet run -c Release --project sim-tests`.
- `unity/Assets/Resources/map.json` is generated. Change `tools/build-map.mjs`, then `npm run map`.
- Everything on screen is built in code when you press Play. `Assets/Scenes/Main` is meant to look empty.
- Every new file under `unity/Assets` needs its `.meta` file.
- The game should look like the real Dar: realistic, not blocky or cartoonish.
