namespace BCCCanteenSystem
{
    public static class Clock
    {
        // Oras sa Pilipinas (UTC+8), tama kahit nasa ibang bansa ang server
        public static DateTime Now => DateTime.UtcNow.AddHours(8);
    }
}
