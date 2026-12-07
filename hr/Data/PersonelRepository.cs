using Microsoft.Data.SqlClient;
using HR.Models;

namespace HR.Data;

public class PersonelRepository
{
    private readonly string _baglantiMetni;

    public PersonelRepository(IConfiguration configuration)
    {
        _baglantiMetni = configuration.GetConnectionString("HRDb")!;
    }

    private Personel SatiriNesneyeCevir(SqlDataReader okuyucu)
    {
        Personel p = new Personel();

        p.PersonelId = okuyucu.GetInt64(okuyucu.GetOrdinal("personel_id"));
        p.DepartmanId = okuyucu.GetInt64(okuyucu.GetOrdinal("departman_id"));
        p.PersonelAd = okuyucu.GetString(okuyucu.GetOrdinal("ad"));
        p.PersonelSoyad = okuyucu.GetString(okuyucu.GetOrdinal("soyad"));
        p.PersonelTc = okuyucu.GetString(okuyucu.GetOrdinal("tc"));
        p.PersonelDogumTarihi = okuyucu.GetDateTime(okuyucu.GetOrdinal("dogum_tarihi"));
        p.PersonelCinsiyet = okuyucu.GetString(okuyucu.GetOrdinal("cinsiyet"));
        p.PersonelTelefon = okuyucu.GetString(okuyucu.GetOrdinal("telefon"));
        p.PersonelEposta = okuyucu.GetString(okuyucu.GetOrdinal("e_posta"));
        p.PersonelPozisyon = okuyucu.GetString(okuyucu.GetOrdinal("pozisyon"));
        p.PersonelIseGirisTarihi = okuyucu.GetDateTime(okuyucu.GetOrdinal("ise_giris_tarihi"));
        p.YillikIzinHakki = okuyucu.GetInt32(okuyucu.GetOrdinal("yillik_izin_hakki"));
        p.CreatedDate = okuyucu.GetDateTime(okuyucu.GetOrdinal("created_date"));
        p.AktifMi = okuyucu.GetBoolean(okuyucu.GetOrdinal("aktif_mi"));

        int fotografNo = okuyucu.GetOrdinal("fotograf_yolu");

        p.FotografYolu = okuyucu.IsDBNull(fotografNo)
            ? null
            : okuyucu.GetString(fotografNo);

        int sutunNo = okuyucu.GetOrdinal("updated_date");

        p.UpdatedDate = okuyucu.IsDBNull(sutunNo)
            ? null
            : okuyucu.GetDateTime(sutunNo);

        return p;
    }

    public List<Personel> DepartmanaGoreGetir(
        long departmanId,
        long kullaniciId)
    {
        List<Personel> liste = new List<Personel>();

        string sql = @"
        SELECT p.personel_id, p.departman_id, p.ad, p.soyad, p.tc,
               p.dogum_tarihi, p.cinsiyet, p.telefon, p.e_posta,
               p.pozisyon, p.ise_giris_tarihi, p.yillik_izin_hakki,
               p.created_date, p.updated_date, p.aktif_mi,
               p.fotograf_yolu,
               d.departman_ad
        FROM personel p
        INNER JOIN departman d
            ON p.departman_id = d.departman_id
            AND p.kullanici_id = d.kullanici_id
        WHERE p.departman_id = @departmanId
          AND p.kullanici_id = @kullaniciId
          AND p.aktif_mi = 1
          AND d.aktif_mi = 1
        ORDER BY p.ad, p.soyad";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@departmanId", departmanId);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    Personel p = SatiriNesneyeCevir(okuyucu);

                    p.DepartmanAdi = okuyucu.GetString(
                        okuyucu.GetOrdinal("departman_ad"));

                    liste.Add(p);
                }
            }
        }

        return liste;
    }

    public List<Personel> TumunuGetir(long kullaniciId)
    {
        List<Personel> liste = new List<Personel>();

        string sql = @"
            SELECT p.personel_id, p.departman_id, p.ad, p.soyad, p.tc,
                   p.dogum_tarihi, p.cinsiyet, p.telefon, p.e_posta,
                   p.pozisyon, p.ise_giris_tarihi, p.yillik_izin_hakki,
                   p.created_date, p.updated_date, p.aktif_mi,
                   p.fotograf_yolu,
                   d.departman_ad
            FROM personel p
            INNER JOIN departman d
                ON p.departman_id = d.departman_id
                AND p.kullanici_id = d.kullanici_id
            WHERE p.kullanici_id = @kullaniciId
              AND p.aktif_mi = 1
            ORDER BY p.ad, p.soyad";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    Personel p = SatiriNesneyeCevir(okuyucu);
                    p.DepartmanAdi = okuyucu.GetString(okuyucu.GetOrdinal("departman_ad"));
                    liste.Add(p);
                }
            }
        }

        return liste;
    }

    public int PersonelSayisiGetir(
        string? arama,
        long kullaniciId,
        long? departmanId,
        string? cinsiyet)
    {
        string sql = @"
        SELECT COUNT(*)
        FROM personel p
        INNER JOIN departman d
            ON p.departman_id = d.departman_id
            AND p.kullanici_id = d.kullanici_id
        WHERE p.kullanici_id = @kullaniciId
          AND p.aktif_mi = 1";

        if (!string.IsNullOrWhiteSpace(arama))
        {
            sql += @" AND (
            p.ad LIKE @arama
            OR p.soyad LIKE @arama
            OR p.tc LIKE @arama
            OR p.telefon LIKE @arama
            OR p.e_posta LIKE @arama
            OR p.pozisyon LIKE @arama
            OR d.departman_ad LIKE @arama
            OR CONCAT(p.ad, ' ', p.soyad) LIKE @arama
            OR CONCAT(p.soyad, ' ', p.ad) LIKE @arama
        )";
        }

        if (departmanId.HasValue)
        {
            sql += " AND p.departman_id = @departmanId";
        }

        if (!string.IsNullOrWhiteSpace(cinsiyet))
        {
            sql += " AND p.cinsiyet = @cinsiyet";
        }

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            if (!string.IsNullOrWhiteSpace(arama))
                komut.Parameters.AddWithValue("@arama", "%" + arama.Trim() + "%");

            if (departmanId.HasValue)
                komut.Parameters.AddWithValue("@departmanId", departmanId.Value);

            if (!string.IsNullOrWhiteSpace(cinsiyet))
                komut.Parameters.AddWithValue("@cinsiyet", cinsiyet);

            baglanti.Open();
            return Convert.ToInt32(komut.ExecuteScalar());
        }
    }

    public List<Personel> AramaVeSayfalamaIleGetir(
    string? arama,
    int sayfa,
    int sayfaBoyutu,
    long kullaniciId,
    long? departmanId,
    string? cinsiyet)
    {
        List<Personel> liste = new List<Personel>();

        string sql = @"
        SELECT p.personel_id, p.departman_id, p.ad, p.soyad, p.tc,
               p.dogum_tarihi, p.cinsiyet, p.telefon, p.e_posta,
               p.pozisyon, p.ise_giris_tarihi, p.yillik_izin_hakki,
               p.created_date, p.updated_date, p.aktif_mi,
               p.fotograf_yolu,
               d.departman_ad
        FROM personel p
        INNER JOIN departman d
            ON p.departman_id = d.departman_id
            AND p.kullanici_id = d.kullanici_id
        WHERE p.kullanici_id = @kullaniciId
          AND p.aktif_mi = 1";

        if (!string.IsNullOrWhiteSpace(arama))
        {
            sql += @" AND (
            p.ad LIKE @arama
            OR p.soyad LIKE @arama
            OR p.tc LIKE @arama
            OR p.telefon LIKE @arama
            OR p.e_posta LIKE @arama
            OR p.pozisyon LIKE @arama
            OR d.departman_ad LIKE @arama
            OR CONCAT(p.ad, ' ', p.soyad) LIKE @arama
            OR CONCAT(p.soyad, ' ', p.ad) LIKE @arama
        )";
        }

        if (departmanId.HasValue)
            sql += " AND p.departman_id = @departmanId";

        if (!string.IsNullOrWhiteSpace(cinsiyet))
            sql += " AND p.cinsiyet = @cinsiyet";

        sql += @"
        ORDER BY p.ad, p.soyad
        OFFSET @offset ROWS FETCH NEXT @limit ROWS ONLY";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            if (!string.IsNullOrWhiteSpace(arama))
                komut.Parameters.AddWithValue("@arama", "%" + arama.Trim() + "%");

            if (departmanId.HasValue)
                komut.Parameters.AddWithValue("@departmanId", departmanId.Value);

            if (!string.IsNullOrWhiteSpace(cinsiyet))
                komut.Parameters.AddWithValue("@cinsiyet", cinsiyet);

            komut.Parameters.AddWithValue("@offset", (sayfa - 1) * sayfaBoyutu);
            komut.Parameters.AddWithValue("@limit", sayfaBoyutu);

            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    Personel p = SatiriNesneyeCevir(okuyucu);

                    p.DepartmanAdi = okuyucu.GetString(
                        okuyucu.GetOrdinal("departman_ad"));

                    liste.Add(p);
                }
            }
        }

        return liste;
    }

    public Personel? IdIleGetir(long id, long kullaniciId)
    {
        Personel? sonuc = null;

        string sql = @"
            SELECT p.personel_id, p.departman_id, p.ad, p.soyad, p.tc,
                   p.dogum_tarihi, p.cinsiyet, p.telefon, p.e_posta,
                   p.pozisyon, p.ise_giris_tarihi, p.yillik_izin_hakki,
                   p.created_date, p.updated_date, p.aktif_mi,
                   p.fotograf_yolu,
                   d.departman_ad
            FROM personel p
            INNER JOIN departman d
                ON p.departman_id = d.departman_id
                AND p.kullanici_id = d.kullanici_id
            WHERE p.personel_id = @id
              AND p.kullanici_id = @kullaniciId
              AND p.aktif_mi = 1";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@id", id);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                if (okuyucu.Read())
                {
                    sonuc = SatiriNesneyeCevir(okuyucu);
                    sonuc.DepartmanAdi = okuyucu.GetString(
                        okuyucu.GetOrdinal("departman_ad"));
                }
            }
        }

        return sonuc;
    }

    public List<Personel> PasifleriGetir(long kullaniciId)
    {
        List<Personel> personeller = new List<Personel>();

        string sql = @"
        SELECT
            p.*,
            d.departman_ad
        FROM personel p
        LEFT JOIN departman d
            ON p.departman_id = d.departman_id
            AND p.kullanici_id = d.kullanici_id
        WHERE p.kullanici_id = @kullaniciId
            AND p.aktif_mi = 0
        ORDER BY p.ad, p.soyad";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    Personel personel = SatiriNesneyeCevir(okuyucu);
                    personel.DepartmanAdi = okuyucu["departman_ad"] == DBNull.Value
    ? string.Empty
    : Convert.ToString(okuyucu["departman_ad"]) ?? string.Empty;

                    personeller.Add(personel);
                }
            }
        }

        return personeller;
    }

    public void Ekle(Personel personel, long kullaniciId)
    {
        string sql = @"
            INSERT INTO personel
            (
                kullanici_id,
                departman_id,
                ad,
                soyad,
                tc,
                dogum_tarihi,
                cinsiyet,
                telefon,
                e_posta,
                pozisyon,
                ise_giris_tarihi,
                yillik_izin_hakki,
                fotograf_yolu,
                created_date,
                updated_date,
                aktif_mi
            )
            SELECT
                @kullaniciId,
                d.departman_id,
                @ad,
                @soyad,
                @tc,
                @dogumTarihi,
                @cinsiyet,
                @telefon,
                @eposta,
                @pozisyon,
                @iseGirisTarihi,
                @yillikIzinHakki,
                @fotografYolu,
                @createdDate,
                NULL,
                1
            FROM departman d
            WHERE d.departman_id = @departmanId
              AND d.kullanici_id = @kullaniciId
              AND d.aktif_mi = 1";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);
            komut.Parameters.AddWithValue("@departmanId", personel.DepartmanId);
            komut.Parameters.AddWithValue("@ad", personel.PersonelAd);
            komut.Parameters.AddWithValue("@soyad", personel.PersonelSoyad);
            komut.Parameters.AddWithValue("@tc", personel.PersonelTc);
            komut.Parameters.AddWithValue("@dogumTarihi", personel.PersonelDogumTarihi);
            komut.Parameters.AddWithValue("@cinsiyet", personel.PersonelCinsiyet);
            komut.Parameters.AddWithValue("@telefon", personel.PersonelTelefon);
            komut.Parameters.AddWithValue("@eposta", personel.PersonelEposta);
            komut.Parameters.AddWithValue("@pozisyon", personel.PersonelPozisyon);
            komut.Parameters.AddWithValue("@iseGirisTarihi", personel.PersonelIseGirisTarihi);
            komut.Parameters.AddWithValue("@yillikIzinHakki", personel.YillikIzinHakki);
            komut.Parameters.AddWithValue("@fotografYolu", (object?)personel.FotografYolu ?? DBNull.Value);
            komut.Parameters.AddWithValue("@createdDate", DateTime.Now);

            baglanti.Open();

            int etkilenenSatir = komut.ExecuteNonQuery();

            if (etkilenenSatir == 0)
            {
                throw new InvalidOperationException(
                    "Seçilen departman bulunamadı veya bu şirkete ait değil.");
            }
        }
    }

    public void Guncelle(Personel personel, long kullaniciId)
    {
        string sql = @"
            UPDATE p
            SET
                p.departman_id = d.departman_id,
                p.ad = @ad,
                p.soyad = @soyad,
                p.tc = @tc,
                p.dogum_tarihi = @dogumTarihi,
                p.cinsiyet = @cinsiyet,
                p.telefon = @telefon,
                p.e_posta = @eposta,
                p.pozisyon = @pozisyon,
                p.ise_giris_tarihi = @iseGirisTarihi,
                p.yillik_izin_hakki = @yillikIzinHakki,
                p.fotograf_yolu = COALESCE(@fotografYolu, p.fotograf_yolu),
                p.updated_date = @updatedDate
            FROM personel p
            INNER JOIN departman d
                ON d.departman_id = @departmanId
                AND d.kullanici_id = @kullaniciId
                AND d.aktif_mi = 1
            WHERE p.personel_id = @id
              AND p.kullanici_id = @kullaniciId
              AND p.aktif_mi = 1";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@departmanId", personel.DepartmanId);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);
            komut.Parameters.AddWithValue("@ad", personel.PersonelAd);
            komut.Parameters.AddWithValue("@soyad", personel.PersonelSoyad);
            komut.Parameters.AddWithValue("@tc", personel.PersonelTc);
            komut.Parameters.AddWithValue("@dogumTarihi", personel.PersonelDogumTarihi);
            komut.Parameters.AddWithValue("@cinsiyet", personel.PersonelCinsiyet);
            komut.Parameters.AddWithValue("@telefon", personel.PersonelTelefon);
            komut.Parameters.AddWithValue("@eposta", personel.PersonelEposta);
            komut.Parameters.AddWithValue("@pozisyon", personel.PersonelPozisyon);
            komut.Parameters.AddWithValue("@iseGirisTarihi", personel.PersonelIseGirisTarihi);
            komut.Parameters.AddWithValue("@yillikIzinHakki", personel.YillikIzinHakki);
            komut.Parameters.AddWithValue("@fotografYolu", (object?)personel.FotografYolu ?? DBNull.Value);
            komut.Parameters.AddWithValue("@updatedDate", DateTime.Now);
            komut.Parameters.AddWithValue("@id", personel.PersonelId);

            baglanti.Open();

            int etkilenenSatir = komut.ExecuteNonQuery();

            if (etkilenenSatir == 0)
            {
                throw new InvalidOperationException(
                    "Personel veya seçilen departman bulunamadı ya da bu şirkete ait değil.");
            }
        }
    }

    public void PasifYap(long id, long kullaniciId)
    {
        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        {
            baglanti.Open();

            using (SqlTransaction transaction = baglanti.BeginTransaction())
            {
                try
                {
                    string personelSql = @"
                    UPDATE personel
                    SET
                        aktif_mi = 0,
                        updated_date = @updatedDate
                    WHERE personel_id = @id
                      AND kullanici_id = @kullaniciId
                      AND aktif_mi = 1";

                    using (SqlCommand personelKomut =
                           new SqlCommand(personelSql, baglanti, transaction))
                    {
                        personelKomut.Parameters.AddWithValue(
                            "@updatedDate", DateTime.Now);

                        personelKomut.Parameters.AddWithValue("@id", id);
                        personelKomut.Parameters.AddWithValue(
                            "@kullaniciId", kullaniciId);

                        int etkilenenSatir = personelKomut.ExecuteNonQuery();

                        if (etkilenenSatir == 0)
                        {
                            transaction.Commit();
                            return;
                        }
                    }

                    string izinSql = @"
                    UPDATE izin
                    SET
                        aktif_mi = 0,
                        updated_date = @updatedDate
                    WHERE personel_id = @id
                      AND kullanici_id = @kullaniciId
                      AND aktif_mi = 1";

                    using (SqlCommand izinKomut =
                           new SqlCommand(izinSql, baglanti, transaction))
                    {
                        izinKomut.Parameters.AddWithValue(
                            "@updatedDate", DateTime.Now);

                        izinKomut.Parameters.AddWithValue("@id", id);
                        izinKomut.Parameters.AddWithValue(
                            "@kullaniciId", kullaniciId);

                        izinKomut.ExecuteNonQuery();
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }
    }

    public int KullanilanYillikIzinGunSayisi(
    long personelId,
    long kullaniciId,
    int yil)
    {
        string sql = @"
            SELECT ISNULL(SUM(i.gun_sayisi), 0)
            FROM izin i
            INNER JOIN personel p
                ON i.personel_id = p.personel_id
                AND i.kullanici_id = p.kullanici_id
            WHERE i.personel_id = @personelId
              AND i.kullanici_id = @kullaniciId
              AND p.kullanici_id = @kullaniciId
              AND i.izin_tipi = N'Yıllık'
              AND i.durum = N'Onaylandı'
              AND i.aktif_mi = 1
              AND YEAR(i.baslangic_tarihi) = @yil";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@personelId", personelId);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);
            komut.Parameters.AddWithValue("@yil", yil);

            baglanti.Open();

            return Convert.ToInt32(komut.ExecuteScalar());
        }
    }

    public bool AktifYap(long id, long kullaniciId)
    {
        string sql = @"
        UPDATE p
        SET
            p.aktif_mi = 1,
            p.updated_date = GETDATE()
        FROM personel p
        INNER JOIN departman d
            ON p.departman_id = d.departman_id
            AND p.kullanici_id = d.kullanici_id
        WHERE p.personel_id = @id
            AND p.kullanici_id = @kullaniciId
            AND p.aktif_mi = 0
            AND d.aktif_mi = 1";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@id", id);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            return komut.ExecuteNonQuery() > 0;
        }
    }
}
