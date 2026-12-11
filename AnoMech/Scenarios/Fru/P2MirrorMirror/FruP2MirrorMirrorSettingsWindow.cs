using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P2MirrorMirror;

public sealed class FruP2MirrorMirrorSettingsWindow
{
    private static readonly string[] SpotNames = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    public FruP2MirrorMirrorStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##frup2mirrormirror"))
        {
            DrawBlue();
            DrawReds();
            DrawBanish();
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.BlueSpot = null;
        Overrides.RedLayout = null;
        Overrides.Pairs = null;
    }

    private void DrawBlue()
    {
        SettingsGrid.Row("Blue mirror:");
        if (ImGui.RadioButton("Auto##mmblue", Overrides.BlueSpot == null)) Overrides.BlueSpot = null;
        for (var i = 0; i < SpotNames.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{SpotNames[i]}##mmblue", Overrides.BlueSpot == i)) Overrides.BlueSpot = i;
        }
    }

    // Each layout named by where the reds sit from the blue mirror, in spots clockwise.
    private void DrawReds()
    {
        SettingsGrid.Row("Red mirrors:");
        if (ImGui.RadioButton("Auto##mmred", Overrides.RedLayout == null)) Overrides.RedLayout = null;
        var offsets = FruP2MirrorMirrorState.RedOffsets;
        for (var i = 0; i < offsets.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"+{offsets[i]}/+{(offsets[i] + 2) % 8}##mmred", Overrides.RedLayout == i)) Overrides.RedLayout = i;
        }
    }

    private void DrawBanish()
    {
        var v = Overrides.Pairs;
        SettingsGrid.Row("Banish III:");
        if (ImGui.RadioButton("Auto##mmbanish", v == null)) Overrides.Pairs = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Pairs##mmbanish", v == true)) Overrides.Pairs = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("Spread##mmbanish", v == false)) Overrides.Pairs = false;
    }
}
