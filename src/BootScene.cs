// QSetNow 부팅 애니메이션 장면 (NowKit/Boot/gen_boot.py 가 만든 파일. 고치려면 거기서)
internal static class BootScene
{
    public static readonly int Light = 0x2FD1B8, Dark = 0x0B8A80, Ms = 980;
    public static readonly string[] Parts =
    {
        "S|M39,34h30a7,7 0 0,1 7,7v26a7,7 0 0,1 -7,7h-30a7,7 0 0,1 -7,-7v-26a7,7 0 0,1 7,-7z|tr 80 480 0 1 io",
        "S|M32,45H76|tr 320 540 0 1",
        "F|M57,49L46,62h8l-3,10l12,-14h-8z|y 520 680 -34 0 i;a 520 580 0 1;p 54 60;s 680 760 1 1.2;s 760 900 1 0.8333",
        "W|680",
    };
}
