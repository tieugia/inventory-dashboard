namespace Inventory.Infrastructure.Seeding;

internal static class DemoRandom
{
    private const double AgeSpread = 1.0;
    private const int MaxAgeDays = 420;
    private const string VinAlphabet = "ABCDEFGHJKLMNPRSTUVWXYZ0123456789";

    public static HealthSpec PickHealth(Random random)
    {
        var totalWeight = DemoCatalog.HealthMix.Sum(healthSpec => healthSpec.Weight);
        var remainingWeight = random.NextDouble() * totalWeight;
        foreach (var healthSpec in DemoCatalog.HealthMix)
        {
            remainingWeight -= healthSpec.Weight;
            if (remainingWeight < 0) return healthSpec;
        }
        return DemoCatalog.HealthMix[^1];
    }

    public static int SampleAgeDays(Random random, double medianDays)
    {
        var standardNormal = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble()))
                             * Math.Cos(2 * Math.PI * random.NextDouble());
        var sampledDays = (int)Math.Round(medianDays * Math.Exp(AgeSpread * standardNormal));
        return Math.Clamp(sampledDays, 0, MaxAgeDays);
    }

    public static int SamplePoisson(Random random, double mean)
    {
        var threshold = Math.Exp(-mean);
        var count = 0;
        for (var product = random.NextDouble(); product > threshold; product *= random.NextDouble())
            count++;
        return count;
    }

    public static string GenerateUniqueVin(Random random, HashSet<string> usedVins)
    {
        while (true)
        {
            var characters = new char[17];
            for (var index = 0; index < characters.Length; index++)
                characters[index] = VinAlphabet[random.Next(VinAlphabet.Length)];

            var vin = new string(characters);
            if (usedVins.Add(vin)) return vin;
        }
    }
}
