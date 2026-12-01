namespace Inventory.Tests;

internal static class Wire
{
    public static SocketsHttpHandler PrimaryOf(HttpMessageHandler handler) => WireInspection.WalkToPrimary(handler);

    public static int MoneyFieldsWithPlaces(string json, int places) => WireInspection.CountMoneyFields(json, places);
}
