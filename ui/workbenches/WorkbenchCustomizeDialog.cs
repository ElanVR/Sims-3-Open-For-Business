using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    internal static class WorkbenchCustomizeDialog
    {
        private static bool busy;

        private static bool Current(Sim actor, OFBWorkbench station, WorkbenchRecipeData recipe, int generation)
        {
            return generation == Bootstrap.Generation && WorkbenchService.Eligible(actor, station)
                && (station.Worker == null || station.Worker == actor)
                && recipe.CanMake(WorkbenchService.Badge(actor, station));
        }

        public static WorkbenchOrder Choose(Sim actor, OFBWorkbench station, WorkbenchRecipeData recipe)
        {
            int generation = Bootstrap.Generation;
            if (busy || !ModalDialog.EnableModalDialogs || recipe == null || !Current(actor, station, recipe, generation))
                return null;
            busy = true;
            try
            {
                string title = WorkbenchCatalog.Text(recipe.TitleKey);
                string name = StringInputDialog.Show(title, WorkbenchCatalog.Text(WorkbenchCatalog.NamePrompt),
                    title, 64, StringInputDialog.Validation.None);
                if (name == null || !Current(actor, station, recipe, generation)) return null;
                string description = WorkbenchCatalog.Text(recipe.DescriptionKey);
                string edited = StringInputDialog.Show(title, WorkbenchCatalog.Text(WorkbenchCatalog.DescriptionPrompt),
                    description, 160, StringInputDialog.Validation.None);
                if (edited == null || !Current(actor, station, recipe, generation)) return null;
                name = name.Trim();
                return new WorkbenchOrder
                {
                    RecipeId = recipe.Id,
                    Name = name.Length == 0 || name == title ? null : name,
                    Description = edited == description ? null : edited
                };
            }
            finally { busy = false; }
        }
    }
}
