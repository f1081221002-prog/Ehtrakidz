namespace Ethrakidz.Live2D
{
    /// <summary>
    /// Daftar parameter rig (mengikuti konvensi nama Live2D Cubism).
    /// Nilai &amp; satuan:
    ///   AngleX/Y/Z      -30..30  derajat (X: + = menghadap kanan layar, Y: + = mendongak, Z: + = miring ke kanan layar)
    ///   BodyAngleX/Z    -10..10  (X: badan menoleh, Z: badan condong)
    ///   Breath          0..1
    ///   EyeL/ROpen      0..1     (L/R = sisi KIRI/KANAN LAYAR)
    ///   EyeBallX/Y      -1..1    (X: + = kanan, Y: + = atas)
    ///   BrowL/RY        -1..1    (+ = naik)
    ///   BrowL/RAngle    -1..1    (+ = sedih/ujung dalam naik, - = marah)
    ///   MouthOpenY      0..1
    ///   MouthForm       -1..1    (+ = senyum, - = manyun/menyempit)
    ///   Hair*, Ribbon, Arm*, Hand*   derajat sway, + = ujung bergerak ke kanan layar (output fisika)
    /// </summary>
    public enum L2D
    {
        AngleX, AngleY, AngleZ,
        BodyAngleX, BodyAngleZ,
        Breath,
        EyeLOpen, EyeROpen, EyeBallX, EyeBallY,
        BrowLY, BrowRY, BrowLAngle, BrowRAngle,
        MouthOpenY, MouthForm,
        HairFront, HairBangs, HairStrands, HairSideL, HairSideR, HairBack, HairAccessory,
        Ribbon,
        ArmL, ArmR, HandL, HandR,
        Count
    }

    public static class L2DInfo
    {
        public static readonly string[] Names = System.Enum.GetNames(typeof(L2D));

        public static void Range(L2D p, out float min, out float max, out float def)
        {
            switch (p)
            {
                case L2D.AngleX: case L2D.AngleY: case L2D.AngleZ: min = -30f; max = 30f; def = 0f; return;
                case L2D.BodyAngleX: case L2D.BodyAngleZ: min = -10f; max = 10f; def = 0f; return;
                case L2D.Breath: min = 0f; max = 1f; def = 0f; return;
                case L2D.EyeLOpen: case L2D.EyeROpen: min = 0f; max = 1f; def = 1f; return;
                case L2D.EyeBallX: case L2D.EyeBallY: min = -1f; max = 1f; def = 0f; return;
                case L2D.BrowLY: case L2D.BrowRY: case L2D.BrowLAngle: case L2D.BrowRAngle: min = -1f; max = 1f; def = 0f; return;
                case L2D.MouthOpenY: min = 0f; max = 1f; def = 0f; return;
                case L2D.MouthForm: min = -1f; max = 1f; def = 0f; return;
                default: min = -10f; max = 10f; def = 0f; return;
            }
        }

        public static bool IsPhysicsOutput(L2D p)
        {
            return p >= L2D.HairFront;
        }
    }
}
