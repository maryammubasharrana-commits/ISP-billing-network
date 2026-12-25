namespace ISPBilling.Models;

// One internet package. All four packages live here, so every page shows the same prices.
// To change a price or a feature, change it in this one list.
public class Plan
{
    public string Id { get; private set; }        // used in the address: /payment?plan=gold
    public string Name { get; private set; }
    public int Price { get; private set; }        // Rs per month
    public string Speed { get; private set; }
    public string Data { get; private set; }
    public string Tagline { get; private set; }
    public bool Popular { get; private set; }
    public string[] Features { get; private set; }

    public Plan(string id, string name, int price, string speed, string data, string tagline, bool popular, string[] features)
    {
        Id = id; Name = name; Price = price; Speed = speed; Data = data;
        Tagline = tagline; Popular = popular; Features = features;
    }

    public static readonly List<Plan> All = new List<Plan>
    {
        new Plan("basic", "Basic", 1500, "50 Mbps", "100 GB", "For light browsing and chat", false,
            new[] { "Up to 50 Mbps speed", "100 GB monthly data", "1 to 2 devices", "Email support" }),

        new Plan("silver", "Silver", 2500, "100 Mbps", "250 GB", "For a small family", false,
            new[] { "Up to 100 Mbps speed", "250 GB monthly data", "3 to 5 devices", "Email and phone support" }),

        new Plan("gold", "Gold", 3500, "200 Mbps", "500 GB", "Best for streaming and study", true,
            new[] { "Up to 200 Mbps speed", "500 GB monthly data", "5 to 8 devices", "Priority support" }),

        new Plan("premium", "Premium", 5500, "500 Mbps", "Unlimited", "For heavy users and offices", false,
            new[] { "Up to 500 Mbps speed", "Unlimited data", "10+ devices", "24/7 priority support" })
    };

    public static Plan Find(string id)
    {
        foreach (Plan p in All)
        {
            if (p.Id == (id ?? "").ToLower()) return p;
        }
        return null;
    }
}
