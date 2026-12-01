using System;
using TMPro;

namespace ItemDuplicator
{
    /// <summary>
    /// Machine item + window, modelled on MachineChemFinisher.ChemFinisher().
    /// Panel order is also the save order: NEVER reorder or insert panels in a later version, only append.
    /// </summary>
    internal static class DuplicatorMachine
    {
        public const string ItemId = "itemduplicator_duplicator";
        public const long EndgameValue = 20000;
        private const string SpriteName = "itemduplicator_duplicator";

        private static string L(string key, params object[] args) => ModHelper.GetLocalized(DuplicatorMod.ModId, key, args);

        public static GameItem Create()
        {
            // Panels: power (battery slot) first (owner rule for new machines), then input slot, output slot
            // (both resize to the item), and cost/status/button. Panel order is save order.
            var input = new GameSlotInventory();
            var output = new GameSlotInventory();
            var battery = new GameSlotInventory();
            var costText = new MachineryText("", 6, HorizontalAlignmentOptions.Center, false);
            var statusText = new MachineryText("", 6, HorizontalAlignmentOptions.Center, false);
            var button = new MachineryButton(L("ui_copy"), null, -1, -1);
            var controls = MachineryStack.Vertical(new PixelElement[] { costText, statusText, button });

            var window = MachineHelper.CreateMachineryWindow(true, new[]
            {
                MachineHelper.PowerPanel(battery),
                MachineHelper.Panel(L("label_input"), input, "input", true),
                MachineHelper.Panel(L("label_output"), output, "output", true),
                MachineHelper.Panel(L("label_control"), controls, "control", true),
            });

            // Own art: Textures/Items/itemduplicator_duplicator.png (48x48 = 3x3 cells, same footprint as the 3D printer).
            // Mod sprites are keyed by file name; the shape is built from the sprite (16 px per cell).
            var machine = ItemDirectory.CreateEmptyItem(null)
                .SetContentWindow(window)
                .SetSpriteAndShapeFromMod(DuplicatorMod.ModId, SpriteName);
            machine.name = L("machine_name");
            machine.shortDescription = L("machine_desc");
            machine.unitValue = EndgameValue; // priced like the other hypertech endgame items (Storage Bay 10,000, Turbo Booster 15,000)
            machine.SetGameItemType("MACHINE");
            machine.EnableTag("CONTAINER_TAG", false);
            MachineHelper.SetupBatterySlot(battery, machine); // only batteries fit; the copy cost is drawn from it
            // Vanilla machine power, like the Chem Finisher and the Deal Maker, which declare their per-use draw this way
            // (owner, 2026-12-01: vanilla first): the game's tooltip then shows "Required energy" and, when the battery
            // can't pay, "INSUFFICIENT ENERGY". The declared power is the inserted item's copy cost (0 when empty, so
            // no energy line). InitMachinery also sets the metal machine sounds.
            MachineryHelper.InitMachinery(machine, 0);

            void Refresh()
            {
                var item = input.childItem;
                int cost = 0;
                if (item != null)
                {
                    try { cost = DuplicatorMod.CostFor(item); costText.SetText(L("ui_cost", cost)); }
                    catch (Exception) { cost = 0; costText.SetText(""); }
                }
                else costText.SetText("");
                SetDeclaredPower(machine, cost);
            }

            // Output is take-only for players (drag, shift-click, any insert path). Same pattern as vanilla
            // CraftingHelper / MachineHydroponic: the filter says no, and is opened only while the machine places the copy.
            output.mayInventoryAddItemFunc = (i, inv) => false;

            input.onSlotAddItemEndFunc = (i, inv, slot) => { statusText.SetText(""); Refresh(); };
            input.onSlotRemoveItemEndFunc = (i, inv, slot) => { statusText.SetText(""); Refresh(); };
            machine.onOneSecondItemFunc = (i, inv, slot) => Refresh(); // keeps the cost current (contents, quality, power)

            button.SetCallback(() =>
            {
                bool ok;
                string statusKey;
                int charged;
                output.mayInventoryAddItemFunc = (i, inv) => true;
                try { ok = DuplicatorMod.TryDuplicate(input.childItem, battery.childItem, output, out statusKey, out charged); }
                finally { output.mayInventoryAddItemFunc = (i, inv) => false; }
                statusText.SetText(ok ? L("ui_done", charged) : L(statusKey));
                Refresh();
            });

            return machine;
        }

        /// <summary>The copy cost as the machine's drawn power (and its base, so no module delta shows). Written only on
        /// change and quietly: it runs every second while the player may be dragging the machine.</summary>
        private static void SetDeclaredPower(GameItem machine, int cost)
        {
            foreach (var tag in new[] { "machinery_drawn_power", "MACHINERY_DRAWN_POWER_BASE" })
                if (!machine.IsTag(tag) || machine.GetTagReadonly(tag).GetInt() != cost)
                    machine.ModifyTag(tag, t => t.Enable().SetInt(cost), true);
        }
    }
}
