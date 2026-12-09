===================================================================
C# WinForms - Kalıtım ve Veritabanı Entegrasyonlu Araç Kiralama
===================================================================

1. VERİTABANI KURULUMU
- Klasör içerisindeki 'AracKiralamaDB.sql' dosyasını SQL Server Management Studio (SSMS) ile açıp F5'e basarak çalıştırabilirsiniz.
- Ayrıca uygulama açılışında aktif SQL Server örneğini (., .\SQLEXPRESS veya (localdb)\MSSQLLocalDB) otomatik algılayarak veritabanı ve tabloları kendisi de oluşturur.

2. BAĞLANTI AYARI (CONNECTION STRING)
- Varsayılan bağlantı cümlesi:
  Server=.; Database=AracKiralamaDB; Trusted_Connection=True; TrustServerCertificate=True;

3. PROJEYİ ÇALIŞTIRMA
- ZIP dosyasını klasöre çıkartınız.
- 'AracKiralamaOtomasyonu.sln' dosyasına çift tıklayarak Visual Studio'da açınız ve F5'e basınız.
