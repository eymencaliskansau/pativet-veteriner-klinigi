using System.Globalization;

namespace VetKlinik.Models;

public static class TarihMetin
{
    public static int HaftaSirasi(DayOfWeek gun) => gun == DayOfWeek.Sunday ? 7 : (int)gun;

    public static string GunAdi(DayOfWeek gun) =>
        CultureInfo.GetCultureInfo("tr-TR").DateTimeFormat.GetDayName(gun);
}
