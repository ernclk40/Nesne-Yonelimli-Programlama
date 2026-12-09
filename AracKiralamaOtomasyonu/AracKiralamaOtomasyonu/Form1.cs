using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Windows.Forms;

namespace AracKiralamaOtomasyonu
{
    public partial class Form1 : Form
    {
        // Varsayilan baglanti cumlesi (Acilista otomatik olarak aktif SQL Server sunucusuna uyarlanir)
        string baglantiCumlesi = @"Server=.; Database=AracKiralamaDB; Trusted_Connection=True; TrustServerCertificate=True;";

        Otomobil seciliOtomobil = null;
        string seciliAracDurumu = "";

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            cmbYakitTuru.Items.AddRange(new string[] { "Benzin", "Dizel", "Hibrit", "Elektrik" });
            cmbVitesTuru.Items.AddRange(new string[] { "Manuel", "Otomatik" });
            cmbYakitTuru.SelectedIndex = 0;
            cmbVitesTuru.SelectedIndex = 0;

            if (VeritabaniniHazirla())
            {
                AraclariListele();
                KiralamalariListele();
                GunlukGelirHesapla();
            }
        }

        // Bilgisayardaki aktif SQL Server ornegini bulur; AracKiralamaDB ve tablolar yoksa otomatik olusturur
        private bool VeritabaniniHazirla()
        {
            string[] sunucuAdaylari = { ".", @".\SQLEXPRESS", @"(localdb)\MSSQLLocalDB" };

            foreach (string sunucu in sunucuAdaylari)
            {
                try
                {
                    string masterBaglanti = $@"Server={sunucu}; Database=master; Trusted_Connection=True; TrustServerCertificate=True; Connection Timeout=3;";
                    using (SqlConnection conn = new SqlConnection(masterBaglanti))
                    {
                        conn.Open();
                        SqlCommand dbCmd = new SqlCommand("IF DB_ID('AracKiralamaDB') IS NULL CREATE DATABASE AracKiralamaDB;", conn);
                        dbCmd.ExecuteNonQuery();
                    }

                    baglantiCumlesi = $@"Server={sunucu}; Database=AracKiralamaDB; Trusted_Connection=True; TrustServerCertificate=True;";

                    using (SqlConnection dbConn = new SqlConnection(baglantiCumlesi))
                    {
                        dbConn.Open();
                        string tabloSql = @"
                            IF OBJECT_ID('Araclar', 'U') IS NULL
                            BEGIN
                                CREATE TABLE Araclar (
                                    AracId INT IDENTITY(1,1) PRIMARY KEY,
                                    Marka NVARCHAR(50) NOT NULL,
                                    Model NVARCHAR(50) NOT NULL,
                                    Renk NVARCHAR(30) NOT NULL,
                                    UretimYili INT NOT NULL,
                                    GunlukUcret DECIMAL(10,2) NOT NULL,
                                    KapiSayisi INT NOT NULL,
                                    YakitTuru NVARCHAR(30) NOT NULL,
                                    VitesTuru NVARCHAR(30) NOT NULL,
                                    Durum NVARCHAR(20) NOT NULL DEFAULT 'Müsait'
                                );
                            END

                            IF OBJECT_ID('Kiralamalar', 'U') IS NULL
                            BEGIN
                                CREATE TABLE Kiralamalar (
                                    KiralamaId INT IDENTITY(1,1) PRIMARY KEY,
                                    AracId INT NOT NULL,
                                    MusteriAdSoyad NVARCHAR(100) NOT NULL,
                                    Telefon NVARCHAR(20) NULL,
                                    BaslangicTarihi DATETIME NOT NULL,
                                    GunSayisi INT NOT NULL,
                                    ToplamUcret DECIMAL(10,2) NOT NULL,
                                    TeslimDurumu NVARCHAR(20) NOT NULL DEFAULT 'Kirada',
                                    CONSTRAINT FK_Kiralamalar_Araclar FOREIGN KEY (AracId) REFERENCES Araclar(AracId)
                                );
                            END";

                        SqlCommand tblCmd = new SqlCommand(tabloSql, dbConn);
                        tblCmd.ExecuteNonQuery();
                    }

                    return true;
                }
                catch
                {
                    // Diger sunucu adayini dene
                }
            }

            MessageBox.Show(
                "Bilgisayarınızda çalışan bir SQL Server servisine bağlanılamadı.\nLütfen SQL Server servisinin açık olduğundan emin olunuz.",
                "SQL Server Bağlantı Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
            return false;
        }

        private void AraclariListele(string aramaMetni = "")
        {
            try
            {
                using (SqlConnection baglanti = new SqlConnection(baglantiCumlesi))
                {
                    string sorgu = "SELECT * FROM Araclar WHERE 1=1";

                    if (!string.IsNullOrWhiteSpace(aramaMetni))
                        sorgu += " AND (Marka LIKE @Arama OR Model LIKE @Arama)";

                    if (chkSadeceMusait.Checked)
                        sorgu += " AND Durum = 'Müsait'";

                    SqlDataAdapter da = new SqlDataAdapter(sorgu, baglanti);
                    if (!string.IsNullOrWhiteSpace(aramaMetni))
                        da.SelectCommand.Parameters.AddWithValue("@Arama", "%" + aramaMetni + "%");

                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvAraclar.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Araçlar listelenirken hata oluştu: " + ex.Message, "Veritabanı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void KiralamalariListele()
        {
            try
            {
                using (SqlConnection baglanti = new SqlConnection(baglantiCumlesi))
                {
                    string sorgu = @"SELECT k.KiralamaId, a.Marka, a.Model, k.MusteriAdSoyad, k.Telefon, 
                                            k.BaslangicTarihi, k.GunSayisi, k.ToplamUcret, k.TeslimDurumu 
                                     FROM Kiralamalar k 
                                     INNER JOIN Araclar a ON k.AracId = a.AracId 
                                     ORDER BY k.KiralamaId DESC";

                    SqlDataAdapter da = new SqlDataAdapter(sorgu, baglanti);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvKiralamalar.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kiralama geçmişi yüklenemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void GunlukGelirHesapla()
        {
            try
            {
                using (SqlConnection baglanti = new SqlConnection(baglantiCumlesi))
                {
                    string sorgu = "SELECT ISNULL(SUM(ToplamUcret), 0) FROM Kiralamalar WHERE CAST(BaslangicTarihi AS DATE) = CAST(GETDATE() AS DATE)";
                    SqlCommand komut = new SqlCommand(sorgu, baglanti);
                    baglanti.Open();
                    decimal bugunkuGelir = Convert.ToDecimal(komut.ExecuteScalar());
                    lblGunlukGelir.Text = $"Bugünkü Toplam Gelir: {bugunkuGelir:N2} TL";
                }
            }
            catch
            {
                lblGunlukGelir.Text = "Bugünkü Toplam Gelir: 0,00 TL";
            }
        }

        private void btnAracEkle_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMarka.Text) || string.IsNullOrWhiteSpace(txtModel.Text) || string.IsNullOrWhiteSpace(txtRenk.Text))
            {
                MessageBox.Show("Marka, Model ve Renk alanları boş bırakılamaz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!int.TryParse(txtUretimYili.Text.Trim(), out int uretimYili) || uretimYili < 1950 || uretimYili > DateTime.Now.Year + 1)
            {
                MessageBox.Show("Lütfen geçerli bir sayısal üretim yılı giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string ucretMetni = txtGunlukUcret.Text.Trim().Replace(',', '.');
            if (!decimal.TryParse(ucretMetni, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal gunlukUcret) || gunlukUcret <= 0)
            {
                MessageBox.Show("Günlük ücret 0'dan büyük bir sayı olmalıdır!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Otomobil yeniOtomobil = new Otomobil(
                txtMarka.Text.Trim(),
                txtModel.Text.Trim(),
                txtRenk.Text.Trim(),
                uretimYili,
                gunlukUcret,
                (int)nudKapiSayisi.Value,
                cmbYakitTuru.Text,
                cmbVitesTuru.Text
            );

            try
            {
                using (SqlConnection baglanti = new SqlConnection(baglantiCumlesi))
                {
                    string sorgu = @"INSERT INTO Araclar (Marka, Model, Renk, UretimYili, GunlukUcret, KapiSayisi, YakitTuru, VitesTuru, Durum) 
                                     VALUES (@Marka, @Model, @Renk, @UretimYili, @GunlukUcret, @KapiSayisi, @YakitTuru, @VitesTuru, 'Müsait')";

                    SqlCommand komut = new SqlCommand(sorgu, baglanti);
                    komut.Parameters.AddWithValue("@Marka", yeniOtomobil.Marka);
                    komut.Parameters.AddWithValue("@Model", yeniOtomobil.Model);
                    komut.Parameters.AddWithValue("@Renk", yeniOtomobil.Renk);
                    komut.Parameters.AddWithValue("@UretimYili", yeniOtomobil.UretimYili);
                    komut.Parameters.AddWithValue("@GunlukUcret", yeniOtomobil.GunlukUcret);
                    komut.Parameters.AddWithValue("@KapiSayisi", yeniOtomobil.KapiSayisi);
                    komut.Parameters.AddWithValue("@YakitTuru", yeniOtomobil.YakitTuru);
                    komut.Parameters.AddWithValue("@VitesTuru", yeniOtomobil.VitesTuru);

                    baglanti.Open();
                    komut.ExecuteNonQuery();
                }

                MessageBox.Show("Otomobil başarıyla eklendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                AlanlariTemizle();
                AraclariListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Araç kaydedilirken SQL hatası oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvAraclar_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                SecilenAracBilgileriniGetir(dgvAraclar.Rows[e.RowIndex]);
            }
        }

        private void SecilenAracBilgileriniGetir(DataGridViewRow satir)
        {
            txtSecilenAracId.Text = satir.Cells["AracId"].Value.ToString();
            seciliAracDurumu = satir.Cells["Durum"].Value.ToString();

            seciliOtomobil = new Otomobil(
                satir.Cells["Marka"].Value.ToString(),
                satir.Cells["Model"].Value.ToString(),
                satir.Cells["Renk"].Value.ToString(),
                Convert.ToInt32(satir.Cells["UretimYili"].Value),
                Convert.ToDecimal(satir.Cells["GunlukUcret"].Value),
                Convert.ToInt32(satir.Cells["KapiSayisi"].Value),
                satir.Cells["YakitTuru"].Value.ToString(),
                satir.Cells["VitesTuru"].Value.ToString()
            );

            lblSecilenAracBilgi.Text = $"{seciliOtomobil.AracBilgiGetir()} | Durum: {seciliAracDurumu}";
            lblToplamUcret.Text = "0,00 TL";
        }

        private void btnHesapla_Click(object sender, EventArgs e)
        {
            if (seciliOtomobil == null || string.IsNullOrEmpty(txtSecilenAracId.Text))
            {
                MessageBox.Show("Lütfen önce listeden bir araç seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int gun = (int)nudGunSayisi.Value;
            if (gun <= 0)
            {
                MessageBox.Show("Gün sayısı en az 1 olmalıdır!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal toplamUcret = seciliOtomobil.KiralamaUcretiHesapla(gun);
            lblToplamUcret.Text = $"{toplamUcret:N2} TL";
        }

        private void btnKirala_Click(object sender, EventArgs e)
        {
            if (seciliOtomobil == null || string.IsNullOrEmpty(txtSecilenAracId.Text))
            {
                MessageBox.Show("Lütfen listeden kiralanacak aracı seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (seciliAracDurumu == "Kirada")
            {
                MessageBox.Show("Bu araç şu anda kirada! Tekrar kiralanamaz.", "İşlem Engellendi", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtMusteri.Text))
            {
                MessageBox.Show("Müşteri adı ve soyadı boş bırakılamaz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int gun = (int)nudGunSayisi.Value;
            if (gun <= 0)
            {
                MessageBox.Show("Kiralama gün sayısı 0 olamaz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int aracId = Convert.ToInt32(txtSecilenAracId.Text);
            decimal toplamUcret = seciliOtomobil.KiralamaUcretiHesapla(gun);
            lblToplamUcret.Text = $"{toplamUcret:N2} TL";

            try
            {
                using (SqlConnection baglanti = new SqlConnection(baglantiCumlesi))
                {
                    baglanti.Open();

                    string ekleSorgu = @"INSERT INTO Kiralamalar (AracId, MusteriAdSoyad, Telefon, BaslangicTarihi, GunSayisi, ToplamUcret, TeslimDurumu) 
                                         VALUES (@AracId, @Musteri, @Telefon, @Tarih, @Gun, @ToplamUcret, 'Kirada')";

                    SqlCommand komut = new SqlCommand(ekleSorgu, baglanti);
                    komut.Parameters.AddWithValue("@AracId", aracId);
                    komut.Parameters.AddWithValue("@Musteri", txtMusteri.Text.Trim());
                    komut.Parameters.AddWithValue("@Telefon", txtTelefon.Text.Trim());
                    komut.Parameters.AddWithValue("@Tarih", dtpBaslangic.Value);
                    komut.Parameters.AddWithValue("@Gun", gun);
                    komut.Parameters.AddWithValue("@ToplamUcret", toplamUcret);
                    komut.ExecuteNonQuery();
                }

                AracDurumGuncelle(aracId, "Kirada");

                MessageBox.Show($"Araç başarıyla kiralandı.\nToplam Tutar: {toplamUcret:N2} TL", "Kiralama Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                KiralamaAlanlariniTemizle();
                AraclariListele();
                KiralamalariListele();
                GunlukGelirHesapla();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kiralama sırasında SQL hatası oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnTeslimAl_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtSecilenAracId.Text))
            {
                MessageBox.Show("Lütfen teslim alınacak aracı listeden seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (seciliAracDurumu != "Kirada")
            {
                MessageBox.Show("Seçilen araç zaten müsait durumda!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int aracId = Convert.ToInt32(txtSecilenAracId.Text);

            try
            {
                using (SqlConnection baglanti = new SqlConnection(baglantiCumlesi))
                {
                    baglanti.Open();
                    string sorgu = "UPDATE Kiralamalar SET TeslimDurumu = 'Teslim Edildi' WHERE AracId = @AracId AND TeslimDurumu = 'Kirada'";
                    SqlCommand komut = new SqlCommand(sorgu, baglanti);
                    komut.Parameters.AddWithValue("@AracId", aracId);
                    komut.ExecuteNonQuery();
                }

                AracDurumGuncelle(aracId, "Müsait");

                MessageBox.Show("Araç teslim alındı ve durumu tekrar 'Müsait' yapıldı.", "Teslim Alındı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                KiralamaAlanlariniTemizle();
                AraclariListele();
                KiralamalariListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Teslim alma sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnAracSil_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtSecilenAracId.Text))
            {
                MessageBox.Show("Lütfen silmek istediğiniz aracı seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int aracId = Convert.ToInt32(txtSecilenAracId.Text);

            try
            {
                using (SqlConnection baglanti = new SqlConnection(baglantiCumlesi))
                {
                    baglanti.Open();

                    SqlCommand kontrolKomut = new SqlCommand("SELECT COUNT(*) FROM Kiralamalar WHERE AracId = @AracId", baglanti);
                    kontrolKomut.Parameters.AddWithValue("@AracId", aracId);
                    int gecmisSayisi = (int)kontrolKomut.ExecuteScalar();

                    if (gecmisSayisi > 0)
                    {
                        MessageBox.Show("Bu aracın kiralama geçmişi bulunduğu için silinemez!", "Silme Engellendi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    SqlCommand silKomut = new SqlCommand("DELETE FROM Araclar WHERE AracId = @AracId", baglanti);
                    silKomut.Parameters.AddWithValue("@AracId", aracId);
                    silKomut.ExecuteNonQuery();
                }

                MessageBox.Show("Araç kaydı silindi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                KiralamaAlanlariniTemizle();
                AraclariListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Silme işlemi sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AracDurumGuncelle(int id, string durum)
        {
            using (SqlConnection baglanti = new SqlConnection(baglantiCumlesi))
            {
                string sorgu = "UPDATE Araclar SET Durum = @Durum WHERE AracId = @Id";
                SqlCommand komut = new SqlCommand(sorgu, baglanti);
                komut.Parameters.AddWithValue("@Durum", durum);
                komut.Parameters.AddWithValue("@Id", id);
                baglanti.Open();
                komut.ExecuteNonQuery();
            }
        }

        private void AlanlariTemizle()
        {
            txtMarka.Clear();
            txtModel.Clear();
            txtRenk.Clear();
            txtUretimYili.Clear();
            txtGunlukUcret.Clear();
            nudKapiSayisi.Value = 4;
            cmbYakitTuru.SelectedIndex = 0;
            cmbVitesTuru.SelectedIndex = 0;
        }

        private void KiralamaAlanlariniTemizle()
        {
            txtSecilenAracId.Clear();
            lblSecilenAracBilgi.Text = "Seçilen Araç: Yok";
            txtMusteri.Clear();
            txtTelefon.Clear();
            nudGunSayisi.Value = 0;
            lblToplamUcret.Text = "0,00 TL";
            seciliOtomobil = null;
            seciliAracDurumu = "";
        }

        private void btnAra_Click(object sender, EventArgs e)
        {
            AraclariListele(txtAra.Text.Trim());
        }

        private void chkSadeceMusait_CheckedChanged(object sender, EventArgs e)
        {
            AraclariListele(txtAra.Text.Trim());
        }
    }
}
