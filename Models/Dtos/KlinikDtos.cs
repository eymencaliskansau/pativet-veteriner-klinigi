namespace VetKlinik.Models.Dtos;

public record HizmetDto(int Id, string Ad, int SureDakika, decimal Ucret);

public record HayvanOzetDto(int Id, string Ad, string Tur, string Irk, DateOnly DogumTarihi, decimal Kilo);

public record HekimDto(int Id, string Ad, string Unvan, IReadOnlyList<string> Uzmanliklar, IReadOnlyList<string> Hizmetler);

public record UygunSaatDto(int HekimId, string HekimAdi, DateTime Baslangic, DateTime Bitis);

public record UygunSaatCevabi(string? Mesaj, IReadOnlyList<UygunSaatDto> Saatler);

public record AsiDto(int Id, string AsiAdi, DateOnly UygulamaTarihi, DateOnly? SonrakiDozTarihi, string? Not, bool Yaklasiyor);

public record AsiTakvimCevabi(int HayvanId, string HayvanAdi, IReadOnlyList<AsiDto> Kayitlar);

public record HizmetRaporDto(int HizmetId, string Hizmet, int RandevuSayisi, decimal Ciro);

public record RandevuOlusturDto(int EvcilHayvanId, int HizmetId, int VeterinerHekimId, DateTime Baslangic);

public record RandevuOzetDto(
    int Id,
    string Hayvan,
    string Hizmet,
    string Hekim,
    DateTime Baslangic,
    DateTime Bitis,
    decimal Ucret,
    string Durum);
