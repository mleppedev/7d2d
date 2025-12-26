using System;
using System.Collections.Generic;
using UnityEngine;

namespace AutoDepositNpc
{
    internal static class DepositLogic
    {
        internal static void TryDepositFromPlayerIntoNearbyStorage(EntityTrader trader, EntityAlive entityFocusing)
        {
            try
            {
                if (trader == null || entityFocusing == null)
                {
                    return;
                }

                // Only run server-side.
                var world = GameManager.Instance?.World;
                if (world == null || world.IsRemote())
                {
                    return;
                }

                var player = entityFocusing as EntityPlayer;
                if (player == null)
                {
                    return;
                }

                var traderClassName = EntityClass.GetEntityClassName(trader.entityClass) ?? string.Empty;

                if (!Settings.IsAllowedTraderName(traderClassName))
                {
                    Debug.Log($"[AutoDepositNpc] Activated trader '{traderClassName}' (ignored; AllowedTraderEntityClassName='{Settings.AllowedTraderEntityClassName}')");
                    return;
                }

                Debug.Log($"[AutoDepositNpc] Activated trader '{traderClassName}'");

                var playerId = TryGetPersistentPlayerId(player);

                var center = trader.GetBlockPosition();
                var containers = FindNearbyLootables(world, center, Settings.Radius, Settings.YRadius, Settings.OnlyPlayerStorage, playerId);
                if (containers.Count == 0)
                {
                    return;
                }

                int movedTotal = 0;

                movedTotal += ProcessBag(player, containers);
                // NOTE: User request was specifically "bolso" (backpack). Toolbelt/inventory is intentionally not moved.
                // If you want toolbelt included, we can add a setting.

                if (movedTotal > 0)
                {
                    Debug.Log($"[AutoDepositNpc] Moved {movedTotal} item(s) for {player.GetDebugName()}");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AutoDepositNpc] Deposit failed: {ex}");
            }
        }

        private static int ProcessBag(EntityPlayer player, List<ITileEntityLootable> containers)
        {
            var bag = player.bag;
            if (bag == null)
            {
                return 0;
            }

            var slots = bag.GetSlots();
            if (slots == null)
            {
                return 0;
            }

            int moved = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                var src = slots[i];
                if (src.IsEmpty() || src.count <= 0)
                {
                    continue;
                }

                if (Settings.IsBlacklisted(src))
                {
                    continue;
                }

                var originalCount = src.count;
                MoveStackIntoContainers(ref src, containers);

                if (src.count != originalCount)
                {
                    moved += (originalCount - src.count);
                    bag.SetSlot(i, src.count > 0 ? src : ItemStack.Empty, true);
                }
            }

            return moved;
        }

        private static int ProcessInventory(EntityPlayer player, List<ITileEntityLootable> containers)
        {
            var inv = player.inventory;
            if (inv == null)
            {
                return 0;
            }

            var slots = inv.GetSlots();
            if (slots == null)
            {
                return 0;
            }

            int moved = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                var src = slots[i];
                if (src.IsEmpty() || src.count <= 0)
                {
                    continue;
                }

                if (Settings.IsBlacklisted(src))
                {
                    continue;
                }

                var originalCount = src.count;
                MoveStackIntoContainers(ref src, containers);

                if (src.count != originalCount)
                {
                    moved += (originalCount - src.count);
                    inv.SetItem(i, src.count > 0 ? src : ItemStack.Empty);
                }
            }

            return moved;
        }

        private static void MoveStackIntoContainers(ref ItemStack src, List<ITileEntityLootable> containers)
        {
            if (src.IsEmpty() || src.count <= 0)
            {
                return;
            }

            // Pass 1: fill existing compatible stacks first.
            foreach (var lootable in containers)
            {
                if (src.count <= 0)
                {
                    break;
                }

                if (lootable == null)
                {
                    continue;
                }

                if (!ContainerQualifiesForItem(lootable, src, Settings.FillExistingStacksOnly))
                {
                    continue;
                }

                var dstSlots = lootable.items;
                if (dstSlots == null)
                {
                    continue;
                }

                for (int j = 0; j < dstSlots.Length; j++)
                {
                    if (src.count <= 0)
                    {
                        break;
                    }

                    var dst = dstSlots[j];
                    if (dst.IsEmpty() || dst.count <= 0)
                    {
                        continue;
                    }

                    if (!dst.CanStackWith(src, true))
                    {
                        continue;
                    }

                    var transfer = dst.StackTransferCount(src);
                    if (transfer <= 0)
                    {
                        continue;
                    }

                    dst.count += transfer;
                    src.count -= transfer;

                    lootable.UpdateSlot(j, dst);
                }
            }

            if (src.count <= 0 || Settings.FillExistingStacksOnly)
            {
                return;
            }

            // Pass 2: create new stacks in empty slots (split by max stack size).
            var maxStack = GetMaxStackSize(src);
            if (maxStack <= 0)
            {
                maxStack = src.count;
            }

            foreach (var lootable in containers)
            {
                if (src.count <= 0)
                {
                    break;
                }

                if (lootable == null)
                {
                    continue;
                }

                if (!ContainerQualifiesForItem(lootable, src, fillExistingOnly: false))
                {
                    continue;
                }

                var dstSlots = lootable.items;
                if (dstSlots == null)
                {
                    continue;
                }

                for (int j = 0; j < dstSlots.Length; j++)
                {
                    if (src.count <= 0)
                    {
                        break;
                    }

                    var dst = dstSlots[j];
                    if (!dst.IsEmpty() && dst.count > 0)
                    {
                        continue;
                    }

                    var move = src.count;
                    if (move > maxStack)
                    {
                        move = maxStack;
                    }

                    var newStack = src;
                    newStack.count = move;

                    lootable.UpdateSlot(j, newStack);
                    src.count -= move;
                }
            }
        }

        private static bool ContainerQualifiesForItem(ITileEntityLootable lootable, ItemStack src, bool fillExistingOnly)
        {
            var dstSlots = lootable.items;
            if (dstSlots == null || dstSlots.Length == 0)
            {
                return false;
            }

            // Prefer containers that already contain a compatible stack.
            for (int i = 0; i < dstSlots.Length; i++)
            {
                var dst = dstSlots[i];
                if (dst.IsEmpty() || dst.count <= 0)
                {
                    continue;
                }

                if (dst.CanStackWith(src, true))
                {
                    return true;
                }
            }

            if (fillExistingOnly)
            {
                return false;
            }

            // If we allow creating new stacks, accept any container with an empty slot.
            for (int i = 0; i < dstSlots.Length; i++)
            {
                var dst = dstSlots[i];
                if (dst.IsEmpty() || dst.count <= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static List<ITileEntityLootable> FindNearbyLootables(World world, Vector3i center, int radius, int yRadius, bool onlyPlayerStorage, PlatformUserIdentifierAbs? playerId)
        {
            var result = new List<ITileEntityLootable>();
            var seen = new HashSet<Vector3i>();

            int xMin = center.x - radius;
            int xMax = center.x + radius;
            int zMin = center.z - radius;
            int zMax = center.z + radius;

            int yMin = center.y - yRadius;
            int yMax = center.y + yRadius;

            for (int y = yMin; y <= yMax; y++)
            {
                for (int z = zMin; z <= zMax; z++)
                {
                    for (int x = xMin; x <= xMax; x++)
                    {
                        var pos = new Vector3i(x, y, z);
                        if (!seen.Add(pos))
                        {
                            continue;
                        }

                        var te = world.GetTileEntity(pos);
                        var lootable = te as ITileEntityLootable;
                        if (lootable == null)
                        {
                            continue;
                        }

                        if (onlyPlayerStorage && !lootable.bPlayerStorage)
                        {
                            continue;
                        }

                        if (lootable.bPlayerBackpack)
                        {
                            continue;
                        }

                        // Security check for player-placed secure containers.
                        if (playerId != null && te != null)
                        {
                            if (!CanPlayerUseTileEntity(te, playerId))
                            {
                                continue;
                            }
                        }

                        // When FillExistingStacksOnly=false, allow empty containers too.
                        if (Settings.FillExistingStacksOnly && lootable.IsEmpty())
                        {
                            continue;
                        }

                        result.Add(lootable);
                    }
                }
            }

            return result;
        }

        private static int GetMaxStackSize(ItemStack src)
        {
            try
            {
                var itemClass = src.itemValue.ItemClass;
                if (itemClass == null)
                {
                    return 0;
                }

                var stackNumber = itemClass.Stacknumber;
                if (stackNumber == null)
                {
                    return 0;
                }

                return stackNumber.Value;
            }
            catch
            {
                return 0;
            }
        }

        private static bool CanPlayerUseTileEntity(TileEntity te, PlatformUserIdentifierAbs playerId)
        {
            // Covers TileEntitySecureLootContainer, TileEntitySecure, TileEntityVendingMachine, signs, etc.
            var secure = te as TileEntitySecure;
            if (secure != null)
            {
                if (secure.IsLocked() && !secure.IsOwner(playerId) && !secure.IsUserAllowed(playerId))
                {
                    return false;
                }

                return true;
            }

            var secureLoot = te as TileEntitySecureLootContainer;
            if (secureLoot != null)
            {
                if (secureLoot.IsLocked() && !secureLoot.IsOwner(playerId) && !secureLoot.IsUserAllowed(playerId))
                {
                    return false;
                }

                return true;
            }

            return true;
        }

        private static PlatformUserIdentifierAbs? TryGetPersistentPlayerId(EntityPlayer player)
        {
            try
            {
                var cm = ConnectionManager.Instance;
                if (cm == null)
                {
                    return null;
                }

                var cInfo = cm.Clients?.ForEntityId(player.entityId);
                if (cInfo == null)
                {
                    return null;
                }

                return GameManager.Instance?.getPersistentPlayerID(cInfo);
            }
            catch
            {
                return null;
            }
        }
    }
}
