using System;
using System.Collections.Generic;
using TMPro;
using static FoodPrinter.Common;

namespace FoodPrinter
{
    /// <summary>
    /// The Food Printer machine: its window, settings and printing.
    /// Panel order is also the save order: NEVER reorder or insert panels in a later version, only append.
    /// Order: power (battery slot, owner rule: always first), sugar, protein, fat, minerals, control, output
    /// (control before output and the control column laid out like the Nutrient Bar Dispenser's, owner 2026-11-27),
    /// then the note slot for the quick guide (appended in 1.1.0, so printers saved with 1.0.0 still load).
    /// With Nutrient Bars Diet Expansion the control column also has a recipe switch, ZuFeSa or Keto (owner,
    /// 2026-12-03); it is a button inside the control panel, not a panel, so the save order is unchanged.
    /// </summary>
    internal static class PrinterMachine
    {
        public const string ItemId = "foodprinter_printer";
        public const long Price = 1200; // the Nutrient Bar Dispenser costs 300

        // Machine settings, kept in the machine's own tags so they survive saving (restored in onLoaded).
        private const string UnitsTag = "FOODPRINTER_UNITS_INT";   // volume in 150 ml steps
        private const string UtilTag = "FOODPRINTER_UTIL_INT";
        private const string RecipeTag = "foodPrinterRecipe";      // Nutrition.Recipe; Keto only with Diet Expansion
        private const int DefaultUnits = 1;

        private static MachineryText Text() => new MachineryText("", 6, HorizontalAlignmentOptions.Center, false);

        public static int Units(GameItem machine) => Nutrition.ClampUnits(ReadInt(machine, UnitsTag, DefaultUnits));
        public static int Util(GameItem machine) => Nutrition.ClampUtil(ReadInt(machine, UtilTag, Nutrition.UtilDefault));

        /// <summary>The recipe to print: Keto only while Diet Expansion is on (a saved switch falls back to ZuFeSa).</summary>
        public static Nutrition.Recipe Recipe(GameItem machine)
            => DietExpansion.On ? Nutrition.ClampRecipe(ReadInt(machine, RecipeTag, 0)) : Nutrition.Recipe.ZuFeSa;

        public static string TooltipLine(GameItem machine)
            => L("tip_next", Nutrition.Ml(Nutrition.CubeUl(Units(machine))), Util(machine));

        private static GameSlotInventory TankSlot()
        {
            var slot = new GameSlotInventory();
            // Any liquid container the player owns (same filter as the dispenser's Container slot).
            slot.mayInventoryAddItemFunc = (item, inv) => GeneralHelper.IsItemOwned(item) && item.IsTag("LIQUID_CONTAINER_TAG");
            slot.SetBackgroundFadeSprite("Items/water_container4", "xl", 0.5f, 0.5f);
            return slot;
        }

        /// <summary>A Food Printer with its quick guide already in the note slot (what the Inventor sells).</summary>
        public static GameItem CreateWithNote()
        {
            var machine = DirectoryMaster.Item(ItemId, true);
            if (machine != null) GraphUtils.TryAcceptAll(machine, Note("note_"), -1);
            return machine;
        }

        public static GameItem Create()
        {
            var battery = new GameSlotInventory();
            var tanks = new[] { TankSlot(), TankSlot(), TankSlot(), TankSlot() };   // sugar, protein, fat, minerals
            var output = new GameGridInventory(6, 4);                                 // same as the dispenser's output
            var note = new GameSlotInventory();                                       // quick guide (post-it), like vanilla machines
            MachineHelper.SetupManualSlot(note);
            output.mayInventoryAddItemFunc = (item, inv) => false;                    // output only

            var sizeText = Text();
            // Volume in 150 ml steps: 1 .. 64 units = 150 ml .. 9.6 l; the cube size follows.
            var sizeSlider = new MachinerySlider(DefaultUnits, -1).SetRange(Nutrition.MinUnits, Nutrition.MaxUnits, 1f);
            var utilText = Text();
            var utilSlider = new MachinerySlider(Nutrition.UtilDefault, -1)
                .SetRange(Nutrition.UtilMin, Nutrition.UtilMax, Nutrition.UtilStep);   // like the dispenser: 70-100 %, steps of 5
            var usesText = Text();
            var cubeText = Text();
            var mixText = Text();
            var fiberText = Text();                                                   // Diet Expansion only
            var balanceText = Text();
            var energyText = Text();
            var statusText = Text();
            var button = new MachineryButton(L("ui_print"), null, -1, -1).SetFillWidth(true);
            // Recipe switch (Diet Expansion only). Read when the window is built; Diet Expansion cannot be turned on
            // or off without a restart.
            bool diet = DietExpansion.On;
            var recipeButton = diet ? new MachineryButton(L("uiRecipe", L("recipe0")), null, -1, -1).SetFillWidth(true) : null;
            // Same order as the dispenser's control column: contents first (slush / macros / balance), then the
            // Utilization and size sliders, the next product, the action button, and the status line last.
            var column = new List<PixelElement> { usesText, mixText };
            if (diet) column.Add(fiberText);
            column.Add(balanceText);
            if (recipeButton != null) column.Add(recipeButton);
            column.AddRange(new PixelElement[] { utilText, utilSlider, sizeText, sizeSlider, cubeText, energyText, button, statusText });
            var controls = MachineryStack.Vertical(column.ToArray());

            var window = MachineHelper.CreateMachineryWindow(true, new[]
            {
                MachineHelper.PowerPanel(battery),
                MachineHelper.Panel(L("label_sugar"), tanks[0], "sugar", true),
                MachineHelper.Panel(L("label_protein"), tanks[1], "protein", true),
                MachineHelper.Panel(L("label_fat"), tanks[2], "fat", true),
                MachineHelper.Panel(L("label_minerals"), tanks[3], "minerals", true),
                MachineHelper.Panel(L("label_control"), controls, "control", true),
                MachineHelper.Panel(L("label_output"), output, "output", true),
                MachineHelper.NotePanel(note),
            });

            // Own art: Textures/Items/foodprinter_printer.png (48x48 = 3x3 cells).
            var machine = NewItem(ItemId).SetContentWindow(window);
            machine.name = L("machine_name");
            machine.shortDescription = L("machine_desc");
            machine.flavorText = L("machine_flavor");
            machine.unitValue = Price;
            machine.SetGameItemType("MACHINE");
            machine.EnableTag("CONTAINER_TAG", false);
            MachineHelper.SetupBatterySlot(battery, machine);
            // Vanilla machine power, like the Chem Finisher declares its per-use draw (owner, 2026-12-01: vanilla first):
            // the game's tooltip shows "Required energy" for the next cube and "INSUFFICIENT ENERGY" when the battery
            // can't pay. InitMachinery also sets the metal machine sounds.
            MachineryHelper.InitMachinery(machine, 0);
            WriteInt(machine, UnitsTag, DefaultUnits);
            WriteInt(machine, UtilTag, Nutrition.UtilDefault);

            GameItem[] Tanks() => new[] { tanks[0].childItem, tanks[1].childItem, tanks[2].childItem, tanks[3].childItem };

            void Refresh()
            {
                try
                {
                    int units = Units(machine), util = Util(machine);
                    var recipe = Recipe(machine);
                    var p = Plan(units, util, recipe, Tanks());
                    var m = p.Makeup;
                    recipeButton?.SetText(L("uiRecipe", L("recipe" + (int)recipe)));
                    sizeText.SetText(L("ui_size", Nutrition.Ml(Nutrition.CubeUl(units)), Nutrition.SideFor(units)));
                    utilText.SetText(L("ui_util", util));
                    usesText.SetText(L("ui_uses", Nutrition.Ml(p.Drawn[0]), Nutrition.Ml(p.Drawn[1]), Nutrition.Ml(p.Drawn[2]), Nutrition.Ml(p.Drawn[3])));
                    cubeText.SetText(L("ui_cube", m.Kcal, Cubes.GradeName(m.Grade)));
                    mixText.SetText(m.Diet
                        ? L("uiMixAlcohol", m.ProteinPct, m.CarbsPct, m.FatPct, m.SaltBp / 100, Nutrition.Pct(m.TrashBp), m.AlcoholPct)
                        : L("ui_mix", m.ProteinPct, m.CarbsPct, m.FatPct, m.SaltBp / 100, Nutrition.Pct(m.TrashBp)));
                    if (m.Diet) fiberText.SetText(L("uiFiber", m.FiberPct, m.NetCarbsPct));
                    balanceText.SetText(L("ui_balance", L("balance_" + m.PurityBand), L("balance_" + m.NutrientBand)));
                    energyText.SetText(p.Energy > 0 ? L("ui_energy", p.Energy) : L("ui_energy_free"));
                    SetDeclaredPower(machine, Math.Max(0, p.Energy));
                }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] refresh failed: " + e); }
            }

            void Changed() { statusText.SetText(""); Refresh(); }

            sizeSlider.onChanged = v => { WriteInt(machine, UnitsTag, Nutrition.ClampUnits((int)Math.Round(v))); Changed(); };
            recipeButton?.SetCallback(() =>
            {
                var next = Recipe(machine) == Nutrition.Recipe.Keto ? Nutrition.Recipe.ZuFeSa : Nutrition.Recipe.Keto;
                WriteInt(machine, RecipeTag, (int)next);
                Changed();
            });
            utilSlider.onChanged = v => { WriteInt(machine, UtilTag, Nutrition.ClampUtil((int)Math.Round(v))); Changed(); };
            foreach (var tank in tanks)
            {
                tank.onSlotAddItemEndFunc += (i, inv, slot) => Changed();
                tank.onSlotRemoveItemEndFunc += (i, inv, slot) => Changed();
            }

            // After loading a save, put the sliders back to the stored settings.
            machine.onLoaded += loaded =>
            {
                sizeSlider.SetInt(Units(loaded), false);
                utilSlider.SetInt(Util(loaded), false);
                Refresh();
            };
            machine.onOneSecondItemFunc = (i, inv, slot) => Refresh(); // tanks change when liquids are poured in place

            button.SetCallback(() =>
            {
                TryPrint(Units(machine), Util(machine), Recipe(machine), Tanks(), battery.childItem, output, out string statusKey, out object[] args);
                statusText.SetText(L(statusKey, args));
                Refresh();
            });

            Refresh();
            return machine;
        }

        /// <summary>The next cube's energy as the machine's drawn power (and its base, so no module delta shows). Written
        /// only on change and quietly: Refresh runs every second while the player may be dragging the machine.</summary>
        private static void SetDeclaredPower(GameItem machine, int energy)
        {
            foreach (var tag in new[] { "machinery_drawn_power", "MACHINERY_DRAWN_POWER_BASE" })
                if (!machine.IsTag(tag) || machine.GetTagReadonly(tag).GetInt() != energy)
                    machine.ModifyTag(tag, t => t.Enable().SetInt(energy), true);
        }

        // ---------------------------------------------------------------- printing

        /// <summary>What the next cube would take and become, without changing anything.</summary>
        private sealed class Preview
        {
            public long[] Drawn;
            public int ShortTank = -1;   // 0 sugar, 1 protein, 2 fat, 3 minerals; -1 = enough everywhere
            public Dictionary<string, long> Contents;
            public Nutrition.Makeup Makeup;
            public int Energy;
        }

        private static Preview Plan(int units, int util, Nutrition.Recipe recipe, GameItem[] tanks)
        {
            units = Nutrition.ClampUnits(units);
            util = Nutrition.ClampUtil(util);
            var p = new Preview
            {
                Drawn = Nutrition.DrawnUl(units, util, recipe),
                Contents = new Dictionary<string, long>(),
                Energy = Nutrition.EnergyCost(units, FoodPrinterMod.EnergyPerLitre.Value),
            };
            var kept = Nutrition.KeptUl(units, recipe);
            for (int t = 0; t < Nutrition.TankCount; t++)
            {
                if (p.Drawn[t] <= 0) continue;                 // a Keto Cube takes nothing from the sugar tank
                long volume = GameBridge.Volume(GameBridge.Parts(tanks[t]));
                if (p.ShortTank < 0 && volume < p.Drawn[t]) p.ShortTank = t;
                GameBridge.Slice(tanks[t], p.Drawn[t], kept[t], p.Contents, false);
            }
            p.Makeup = Nutrition.Analyse(p.Contents, util, recipe, DietExpansion.On);
            return p;
        }

        /// <summary>
        /// Prints one cube. Checks the four tanks, power and output room before anything is taken;
        /// liquids and energy are only drawn once the cube is in the output.
        /// Returns a localization key and its arguments for the status line.
        /// </summary>
        private static bool TryPrint(int units, int util, Nutrition.Recipe recipe, GameItem[] tanks, GameItem battery,
            GameGridInventory output, out string statusKey, out object[] args)
        {
            args = Array.Empty<object>();
            units = Nutrition.ClampUnits(units);
            util = Nutrition.ClampUtil(util);

            var plan = Plan(units, util, recipe, tanks);
            if (plan.ShortTank >= 0)
            {
                statusKey = "ui_short_" + plan.ShortTank; // ui_short_0 sugar, _1 protein, _2 fat, _3 minerals
                args = new object[] { Nutrition.Ml(plan.Drawn[plan.ShortTank]) };
                return false;
            }
            if (plan.Makeup.Kcal <= 0) { statusKey = "ui_no_food"; return false; }

            if (plan.Energy > 0 && battery == null) { statusKey = "ui_no_battery"; return false; }
            if (!GameBridge.CanAfford(battery, plan.Energy)) { statusKey = "ui_no_energy"; args = new object[] { plan.Energy }; return false; }

            GameItem cube;
            try { cube = DirectoryMaster.Item(Cubes.IdFor(Nutrition.SideFor(units), recipe), true); }   // smallest cube that holds it
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] could not create a cube: " + e); cube = null; }
            if (cube == null) { statusKey = "ui_failed"; return false; }
            if (!PlaceInOutput(output, cube)) { statusKey = "ui_no_space"; return false; }

            // Placed: take the slices from the four tanks (the surplus of lower utilisation is wasted) and fill the cube.
            var contents = new Dictionary<string, long>();
            var kept = Nutrition.KeptUl(units, recipe);
            for (int t = 0; t < Nutrition.TankCount; t++)
                if (plan.Drawn[t] > 0) GameBridge.Slice(tanks[t], plan.Drawn[t], kept[t], contents, true);
            var makeup = Nutrition.Analyse(contents, util, recipe, DietExpansion.On);
            GameBridge.RunSafe(() => { Cubes.Configure(cube, units, contents, makeup); cube.Validate(); }, "fill cube");
            GameBridge.Pay(battery, plan.Energy);
            var audio = AudioManager.Instance;
            if (audio != null) audio.Play3("click_vintage"); // the dispenser's press sound

            statusKey = "ui_done";
            args = new object[] { makeup.Kcal, Cubes.GradeName(makeup.Grade) };
            return true;
        }
    }
}
