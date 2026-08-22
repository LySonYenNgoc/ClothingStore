using ClothingStore.Models.Entities;

namespace ClothingStore.Helpers;

public static class ShipmentStatusMapper
{
    public static string MapGhnStatus(string providerStatus)
    {
        return providerStatus.ToLowerInvariant() switch
        {
            "ready_to_pick" => ShipmentStatus.ReadyToPick,
            "picking" => ShipmentStatus.Picking,
            "money_collect_picking" => ShipmentStatus.Picking,
            "picked" => ShipmentStatus.InTransit,
            "delivering" => ShipmentStatus.InTransit,
            "delivery_fail" => ShipmentStatus.Failed,
            "delivered" => ShipmentStatus.Delivered,
            "returned" => ShipmentStatus.Returned,
            "cancel" => ShipmentStatus.Cancelled,
            _ => ShipmentStatus.Pending
        };
    }
}
