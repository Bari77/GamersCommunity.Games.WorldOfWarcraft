using GamersCommunity.Core.Tests;
using WorldOfWarcraft.Database.Context;

namespace WorldOfWarcraft.Tests.Integration;

public sealed class ConsumerFixture() : ConsumerFixture<WorldOfWarcraftDbContext>(Consumer.Program.Main);
