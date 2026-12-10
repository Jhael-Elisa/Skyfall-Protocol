using System;
using System.IO;
class FixInterp {
    static void Main() {
        string[] f = new string[] {
            "Assets/01_Scripts/GameModes/GameModeCard.cs",
            "Assets/01_Scripts/Paintball/PaintballTutorial.cs",
            "Assets/01_Scripts/GameModes/CaptureTheFlag/CaptureFlag.cs",
            "Assets/01_Scripts/GameModes/GameModeHUDAdapter.cs",
            "Assets/01_Scripts/Core/OnlineRoom.cs",
            "Assets/01_Scripts/GameModes/GameModeSelectionUI.cs"
        };
        string r = "C:/6toSEM/GAME/Skyfall Protocol";
        foreach(string x in f) {
            string p = r + "/" + x;
            if (!File.Exists(p)) continue;
            string c = File.ReadAllText(p);
            string o = c;
            c = c.Replace("\\$", "$");
            c = c.Replace("\\$", "$");
            if (c != o) {
                File.WriteAllText(p, c);
                Console.WriteLine("Fixed: " + x);
            }
        }
        Console.WriteLine("Done");
    }
}
