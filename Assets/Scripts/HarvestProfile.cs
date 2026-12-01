namespace WheatHarvest
{
    public sealed partial class HarvestGame
    {
        private bool creatingProfile, focusProfileName;
        private string profileNameDraft = "";

        private void BeginProfileSetup()
        {
            creatingProfile = string.IsNullOrEmpty(farm.playerName);
            focusProfileName = creatingProfile;
            CaptureCursor(!creatingProfile);
        }

        private void FinishProfileSetup(string name)
        {
            if (!creatingProfile)
                return;
            name = FarmState.NormalizePlayerName(name);
            if (name.Length == 0)
                return;
            farm.playerName = name;
            world.SetLetterAddress(name);
            creatingProfile = false;
            CaptureCursor(true);
            Save();
        }
    }
}
