namespace Models;

public static class KrvneSkupine
{
    public const string APlus = "A+";
    public const string AMinus = "A-";
    public const string BPlus = "B+";
    public const string BMinus = "B-";
    public const string ABPlus = "AB+";
    public const string ABMinus = "AB-";
    public const string ZeroPlus = "0+";
    public const string ZeroMinus = "0-";

    // Vse dovoljene vrednosti – za preverjanje v controllerjih
    public static readonly string[] Vse = { APlus, AMinus, BPlus, BMinus, ABPlus, ABMinus, ZeroPlus, ZeroMinus };
}