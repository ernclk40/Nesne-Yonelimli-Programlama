using System;

namespace AracKiralamaOtomasyonu
{
    public class Otomobil : Arac
    {
        public int KapiSayisi { get; set; }
        public string YakitTuru { get; set; }
        public string VitesTuru { get; set; }

        public Otomobil(string marka, string model, string renk, int uretimYili, decimal gunlukUcret,
                        int kapiSayisi, string yakitTuru, string vitesTuru)
            : base(marka, model, renk, uretimYili, gunlukUcret)
        {
            this.KapiSayisi = kapiSayisi;
            this.YakitTuru = yakitTuru;
            this.VitesTuru = vitesTuru;
        }

        public decimal KiralamaUcretiHesapla(int gun)
        {
            decimal toplamTutar = this.GunlukUcret * gun;

            // Ekstra 1: Yakıt türü Elektrik olan otomobillere %5 indirim
            if (this.YakitTuru == "Elektrik")
            {
                toplamTutar *= 0.95m;
            }

            // Ekstra 2: 7 gün ve üzeri kiralamalarda toplam ücrete %10 indirim
            if (gun >= 7)
            {
                toplamTutar *= 0.90m;
            }

            return toplamTutar;
        }
    }
}
