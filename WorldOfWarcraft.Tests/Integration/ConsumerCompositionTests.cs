using GamersCommunity.Core.Tests;
using WorldOfWarcraft.Database.Context;

namespace WorldOfWarcraft.Tests.Integration;

[Collection(ConsumerCollection.Name)]
public class ConsumerCompositionTests() : ConsumerCompositionTests<WorldOfWarcraftDbContext>(Consumer.Program.Main);
