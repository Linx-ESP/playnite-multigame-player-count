# Multigame player counts

A Playnite Desktop plugin for sourcing current player counts from game services. Currently, it only reports the number of players in InfinityMP's listed servers.  
  
Since recomps might be named after the game on Playnite it matches some cases to avoid showing counts for entries meant for emulators: 
- Those added by [Recompnite](https://github.com/aHuddini/RecompNite). Hardcoded [here](/source/MultiGamePlayerCounts/Providers/RecompNiteGameMappings.txt).  
- Mappings can be added manually on the settings page
- Those that have an InfinityMP link on their metadata, example: https://infinitymp.dev/apps/mkwmp  
  
This way it shouldn't overlap with Steam's player count and so themes can reuse the same style. Integration on themes requires to modify them. I will link my edited FusionZ and Solaris.  
  
### Services 

- [InfinityMP](https://infinitymp.dev): Doesn't require API keys or anything. Used for some statically recompiled games/ports.  
  
Not included:  
- [iRacing](https://www.iracing.com/). Either connected drivers or currently driving. I think their website showed this count time ago but not anymore, might not be possible or require login.  
- [Rustendo](https://rustendo.network/): also used in recomps/ports but also console? Website shows per game count.  
- [Prentendo](http://pretendo.network/): [No public count](https://github.com/PretendoNetwork/website/issues/320)  
- Steam is already covered by [Steam News and Players Viewer](https://playnite.link/addons.html#NewsViewer_15e03ffe-90f6-4e8e-bd4d-94514777481d)
- Any other ideas are welcome. Preferably that doesn't require logins, API keys maybe.  

## Rest of the README is AI generated, just like the code.

###  How it works (InfinityMP)

- Reads the public Beholder game directory and server listings from `https://beholder.anarqz.dev/v2`.
- Checks RecompNite library games and games with an `https://infinitymp.dev/apps/{game ID}` link automatically. Games from other libraries can also be included with a mapping in plugin settings.
- Uses InfinityMP app links as exact game IDs. RecompNite games can be mapped by Playnite name to an InfinityMP game ID in `source\MultiGamePlayerCounts\Providers\RecompNiteGameMappings.txt`; these hardcoded mappings take precedence over RecompNite name matching. Other eligible games are matched by Playnite name exactly (case-insensitively) against an InfinityMP title, ID, or alias, unless an explicit mapping overrides it.
- Adds the `players` values from that game's active server and room listings. This is a listing population, not a count of every player online across all platforms.
- Caches the game directory for five minutes and each game's listings for 30 seconds. Use **Refresh** to bypass the cache.
- Makes read-only requests; no login or credentials are required.

The compact count control is intended for the active theme's game banner. The plugin's source name is `MultiGamePlayerCounts`, and its element name is `PlayerCountView`. A theme can include it with:

```xml
<ContentControl x:Name="MultiGamePlayerCounts_PlayerCountView" />
```

RecompNite library games and games with an `https://infinitymp.dev/apps/{game ID}` link are checked automatically. For example, a link to `https://infinitymp.dev/apps/mkwmp` uses the InfinityMP game ID `mkwmp`. To include a game from another library without an InfinityMP link, open plugin settings and add one mapping per line in the form `Playnite game name = InfinityMP game ID`, for example `Mario Kart World = mkwmp`. The game ID comes from InfinityMP's public game directory.

To map RecompNite game names directly in source, edit `source\MultiGamePlayerCounts\Providers\RecompNiteGameMappings.txt`. Add one `RecompNite Playnite game name = InfinityMP game ID` entry per line and rebuild the plugin. These exact mappings work even when automatic RecompNite name matching is disabled.

### Build and install for development

Build `MultiGamePlayerCounts.sln` on Windows with the .NET SDK. Playnite SDK and .NET Framework reference assemblies are restored from NuGet.

In Playnite, enable **Settings → For developers → Enable advanced mode**, then add `source\MultiGamePlayerCounts\bin\Release\net462` under **External extensions**. Restart Playnite after building.

### Adding another provider

Providers implement `IPlayerCountProvider` and return a `PlayerCountResult`. Keep each result's source and metric semantics explicit; values with different meanings should not be combined into one total.
  
# Extra

Icon is Diversity 1 from Google Material Icons. [License](https://www.apache.org/licenses/LICENSE-2.0)