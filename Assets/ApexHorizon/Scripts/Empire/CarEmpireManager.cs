// Expanded Car Empire business, dealership, garage, customization & fuel system.
using System;
using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;

namespace ApexHorizon.Empire
{
    [Serializable]
    public class CustomerCarOrder
    {
        public string orderId;
        public string clientName;
        public string requestedVehicleId;
        public int requestedPaintIndex;
        public int minEngineLevel;
        public int payoutCredits;
        public int rewardReputation;
        public bool completed;
    }

    public class CarEmpireManager : MonoBehaviour
    {
        public ApexSaveSystem SaveSystem { get; private set; }
        public List<CustomerCarOrder> ActiveCarOrders { get; } = new List<CustomerCarOrder>();
        public event Action<string> OnVehicleModelRefreshRequested;

        public void Initialize(ApexSaveSystem saveSystem)
        {
            SaveSystem = saveSystem;
            GenerateCustomerOrders();
        }

        public void AddCredits(int amount)
        {
            if (SaveSystem == null) return;
            SaveSystem.Data.credits = Mathf.Max(0, SaveSystem.Data.credits + amount);
            SaveSystem.Save();
            ApexEvents.RaiseCreditsChanged(SaveSystem.Data.credits);
        }

        public void AddReputation(int amount)
        {
            if (SaveSystem == null) return;
            SaveSystem.Data.reputation = Mathf.Max(0, SaveSystem.Data.reputation + amount);
            SaveSystem.Data.driverLevel = 1 + SaveSystem.Data.reputation / 250;
            SaveSystem.Save();
            ApexEvents.RaiseReputationChanged(SaveSystem.Data.reputation);
        }

        public bool OwnsVehicle(string vehicleId)
        {
            return SaveSystem != null && SaveSystem.Data.ownedVehicleIds.Contains(vehicleId);
        }

        public bool TryBuyVehicle(string vehicleId, out string message)
        {
            var spec = VehicleCatalog.GetById(vehicleId);
            if (OwnsVehicle(vehicleId))
            {
                message = "You already own this vehicle.";
                return false;
            }
            if (SaveSystem.Data.reputation < spec.requiredReputation)
            {
                message = $"Requires {spec.requiredReputation} Reputation.";
                return false;
            }
            if (SaveSystem.Data.credits < spec.price)
            {
                message = $"Need ${spec.price:N0} credits.";
                return false;
            }

            SaveSystem.Data.credits -= spec.price;
            SaveSystem.Data.ownedVehicleIds.Add(vehicleId);
            SaveSystem.GetOrCreateCustomization(vehicleId);
            SaveSystem.Data.activeVehicleId = vehicleId;
            SaveSystem.Save();

            ApexEvents.RaiseCreditsChanged(SaveSystem.Data.credits);
            ApexEvents.RaiseVehicleSwitched(vehicleId);
            OnVehicleModelRefreshRequested?.Invoke(vehicleId);
            message = $"Purchased {spec.displayName}!";
            ApexEvents.RaiseNotification(message);
            return true;
        }

        public bool TrySellVehicle(string vehicleId, out string message)
        {
            if (!OwnsVehicle(vehicleId))
            {
                message = "Vehicle not owned.";
                return false;
            }
            if (SaveSystem.Data.ownedVehicleIds.Count <= 1)
            {
                message = "Cannot sell your last remaining vehicle.";
                return false;
            }

            var spec = VehicleCatalog.GetById(vehicleId);
            var cust = SaveSystem.GetOrCreateCustomization(vehicleId);
            int upgradeBonus = (cust.engineLevel + cust.turboLevel + cust.brakesLevel + cust.suspensionLevel + cust.tiresLevel) * 900;
            int resale = Mathf.RoundToInt(spec.price * 0.70f) + upgradeBonus;

            SaveSystem.Data.ownedVehicleIds.Remove(vehicleId);
            SaveSystem.Data.credits += resale;
            SaveSystem.Data.totalCarsSold++;
            if (SaveSystem.Data.activeVehicleId == vehicleId)
            {
                SaveSystem.Data.activeVehicleId = SaveSystem.Data.ownedVehicleIds[0];
                ApexEvents.RaiseVehicleSwitched(SaveSystem.Data.activeVehicleId);
                OnVehicleModelRefreshRequested?.Invoke(SaveSystem.Data.activeVehicleId);
            }
            SaveSystem.Save();

            ApexEvents.RaiseCreditsChanged(SaveSystem.Data.credits);
            message = $"Sold {spec.displayName} for ${resale:N0}!";
            ApexEvents.RaiseNotification(message);
            return true;
        }

        public void SelectActiveVehicle(string vehicleId)
        {
            if (!OwnsVehicle(vehicleId)) return;
            SaveSystem.Data.activeVehicleId = vehicleId;
            SaveSystem.Save();
            ApexEvents.RaiseVehicleSwitched(vehicleId);
            OnVehicleModelRefreshRequested?.Invoke(vehicleId);
        }

        public bool TryUpgradePart(string vehicleId, string partType, out string message)
        {
            var cust = SaveSystem.GetOrCreateCustomization(vehicleId);
            int currentLevel = partType switch
            {
                "engine" => cust.engineLevel,
                "turbo" => cust.turboLevel,
                "brakes" => cust.brakesLevel,
                "suspension" => cust.suspensionLevel,
                "tires" => cust.tiresLevel,
                _ => 5
            };

            if (currentLevel >= 5)
            {
                message = $"{partType} already at Max Level (5).";
                return false;
            }

            int cost = VehicleCatalog.GetUpgradeCost(currentLevel);
            if (SaveSystem.Data.credits < cost)
            {
                message = $"Need ${cost:N0} credits.";
                return false;
            }

            SaveSystem.Data.credits -= cost;
            switch (partType)
            {
                case "engine": cust.engineLevel++; break;
                case "turbo": cust.turboLevel++; break;
                case "brakes": cust.brakesLevel++; break;
                case "suspension": cust.suspensionLevel++; break;
                case "tires": cust.tiresLevel++; break;
            }
            SaveSystem.Save();
            ApexEvents.RaiseCreditsChanged(SaveSystem.Data.credits);
            OnVehicleModelRefreshRequested?.Invoke(vehicleId);
            message = $"Upgraded {partType.ToUpper()} to Tier {currentLevel + 1}!";
            ApexEvents.RaiseNotification(message);
            return true;
        }

        public void SetPaint(string vehicleId, int paintIndex, bool toggleSpoiler = false)
        {
            var cust = SaveSystem.GetOrCreateCustomization(vehicleId);
            cust.paintIndex = Mathf.Clamp(paintIndex, 0, VehicleCatalog.PaintPalette.Length - 1);
            if (toggleSpoiler) cust.hasSpoiler = !cust.hasSpoiler;
            SaveSystem.Save();
            OnVehicleModelRefreshRequested?.Invoke(vehicleId);
        }

        public static readonly string[] RimColorNames = { "Alloy Silver", "Gunmetal", "Matte Black", "Champagne Gold", "Track Bronze", "Pure White" };
        public static readonly Color[] RimColorPalette =
        {
            new Color(0.78f, 0.80f, 0.84f),
            new Color(0.32f, 0.34f, 0.38f),
            new Color(0.10f, 0.10f, 0.12f),
            new Color(0.84f, 0.70f, 0.34f),
            new Color(0.56f, 0.38f, 0.22f),
            new Color(0.92f, 0.93f, 0.95f)
        };

        public void SetRimColor(string vehicleId, int rimColorIndex)
        {
            var cust = SaveSystem.GetOrCreateCustomization(vehicleId);
            cust.rimColorIndex = Mathf.Clamp(rimColorIndex, 0, RimColorPalette.Length - 1);
            SaveSystem.Save();
            OnVehicleModelRefreshRequested?.Invoke(vehicleId);
            ApexEvents.RaiseNotification($"Rims updated: {RimColorNames[cust.rimColorIndex]}");
        }

        public bool TryRepairVehicle(ApexVehicleController vehicle, out string message)
        {
            if (vehicle == null) { message = "No active vehicle."; return false; }
            float missing = 100f - vehicle.CurrentHealth;
            if (missing < 1f) { message = "Vehicle is already in mint condition."; return false; }

            int cost = Mathf.Max(150, Mathf.RoundToInt(missing * 25f));
            if (SaveSystem.Data.credits < cost) { message = $"Repair costs ${cost:N0}."; return false; }

            SaveSystem.Data.credits -= cost;
            vehicle.RepairFull();
            SaveSystem.GetOrCreateCustomization(vehicle.VehicleId).health = 100f;
            SaveSystem.Save();
            ApexEvents.RaiseCreditsChanged(SaveSystem.Data.credits);
            message = $"Repaired vehicle for ${cost:N0}.";
            ApexEvents.RaiseNotification(message);
            return true;
        }

        public bool TryRefuelVehicle(ApexVehicleController vehicle, out string message)
        {
            if (vehicle == null) { message = "No active vehicle."; return false; }
            float missingLiters = vehicle.FuelTankCapacity - vehicle.CurrentFuel;
            if (missingLiters < 1f) { message = "Fuel tank is already full."; return false; }

            int cost = Mathf.Max(40, Mathf.RoundToInt(missingLiters * 4f));
            if (SaveSystem.Data.credits < cost) { message = $"Refuel costs ${cost:N0}."; return false; }

            SaveSystem.Data.credits -= cost;
            vehicle.RefuelFull();
            SaveSystem.GetOrCreateCustomization(vehicle.VehicleId).fuel = 100f;
            SaveSystem.Save();
            ApexEvents.RaiseCreditsChanged(SaveSystem.Data.credits);
            message = $"Refueled tank for ${cost:N0}.";
            ApexEvents.RaiseNotification(message);
            return true;
        }

        private void GenerateCustomerOrders()
        {
            ActiveCarOrders.Clear();
            ActiveCarOrders.Add(new CustomerCarOrder
            {
                orderId = "ord_1", clientName = "Elena Vance (Collector)",
                requestedVehicleId = "kenney_hatchback_sports", requestedPaintIndex = 4,
                minEngineLevel = 1, payoutCredits = 34000, rewardReputation = 140
            });
            ActiveCarOrders.Add(new CustomerCarOrder
            {
                orderId = "ord_2", clientName = "Marcus Sterling (Track Club)",
                requestedVehicleId = "kenney_sedan_sports", requestedPaintIndex = 0,
                minEngineLevel = 2, payoutCredits = 56000, rewardReputation = 220
            });
            ActiveCarOrders.Add(new CustomerCarOrder
            {
                orderId = "ord_3", clientName = "Apex VIP Fleet",
                requestedVehicleId = "kenney_suv_luxury", requestedPaintIndex = 2,
                minEngineLevel = 1, payoutCredits = 78000, rewardReputation = 300
            });
        }

        public bool TryFulfillCarOrder(CustomerCarOrder order, out string message)
        {
            if (order == null || order.completed) { message = "Order already completed."; return false; }
            if (!OwnsVehicle(order.requestedVehicleId))
            {
                message = $"Buy {VehicleCatalog.GetById(order.requestedVehicleId).displayName} first to fulfill this order.";
                return false;
            }
            var cust = SaveSystem.GetOrCreateCustomization(order.requestedVehicleId);
            if (cust.engineLevel < order.minEngineLevel)
            {
                message = $"Requires Engine Tier {order.minEngineLevel}+.";
                return false;
            }

            order.completed = true;
            SaveSystem.Data.totalCarsSold++;
            AddCredits(order.payoutCredits);
            AddReputation(order.rewardReputation);
            message = $"Delivered order for {order.clientName}! +${order.payoutCredits:N0}, +{order.rewardReputation} Rep";
            ApexEvents.RaiseNotification(message);
            return true;
        }
    }
}
