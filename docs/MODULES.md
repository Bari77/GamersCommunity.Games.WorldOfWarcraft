# Modules of the consumer

| Module | Owns (writes) | Offers to the others (`WorldOfWarcraft.Consumer/Modules`) |
|--------|---------------|------------------------------------------------------------|
| Player | players, characters, media, links | `ICharacterDirectory`: a character and its owner |
| Guild | guilds, members, ranks, applications, wall posts, rosters | `ICharacterGuilds`: what happens to the guild when a character changes or is deleted. `IPlayerGuilds`: the same when a player deletes their account |
| Ads | LFG and recruitment ads | `IGuildAds`: removes the ads of a guild. `IPlayerAds`: removes those of a player |
| Home and search | nothing | nothing |

The guild module needs characters; a character needs no guild to exist.

## Rules

- A module never writes another module's tables. It calls the interface of the module that owns them. A `Stage...` method
  only prepares the change, which the caller's `SaveChangesAsync` saves with its own.
- It may read them, with `AsNoTracking`, to build a page. Joins in projections are fine: there is one database.
- `ModuleBoundaryTests` lists the owner of each table and fails when a file breaks these rules. Give a new table or
  service its module there.
- A new table that holds something about a player also goes in `Integration/AccountDataProvider`: in the file they
  download, and in what is erased with their account.
