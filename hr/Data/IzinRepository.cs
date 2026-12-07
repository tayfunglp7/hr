using Microsoft.Data.SqlClient;
using HR.Models;

namespace HR.Data;

public class IzinRepository
{
    private readonly string _baglantiMetni;

    public IzinRepository(IConfiguration configuration)
    {
        _baglantiMetni = configuration.GetConnectionString("HRDb")!;
    }

    private Izin SatiriNesneyeCevir(SqlDataReader okuyucu)
    {
        Izin i = new Izin();

        i.IzinId = okuyucu.GetInt64(okuyucu.GetOrdinal("izin_id"));
        i.PersonelId = okuyucu.GetInt64(okuyucu.GetOrdinal("personel_id"));
        i.IzinTipi = okuyucu.GetString(okuyucu.GetOrdinal("izin_tipi"));
        i.BaslangicTarihi = okuyucu.GetDateTime(okuyucu.GetOrdinal("baslangic_tarihi"));
        i.BitisTarihi = okuyucu.GetDateTime(okuyucu.GetOrdinal("bitis_tarihi"));
        i.GunSayisi = okuyucu.GetInt32(okuyucu.GetOrdinal("gun_sayisi"));
        i.Durum = okuyucu.GetString(okuyucu.GetOrdinal("durum"));
        i.CreatedDate = okuyucu.GetDateTime(okuyucu.GetOrdinal("created_date"));

        int aciklamaSutun = okuyucu.GetOrdinal("aciklama");
        i.Aciklama = okuyucu.IsDBNull(aciklamaSutun)
            ? null
            : okuyucu.GetString(aciklamaSutun);

        int updatedDateSutun = okuyucu.GetOrdinal("updated_date");
        i.UpdatedDate = okuyucu.IsDBNull(updatedDateSutun)
            ? null
            : okuyucu.GetDateTime(updatedDateSutun);

        i.AktifMi = okuyucu.GetBoolean(okuyucu.GetOrdinal("aktif_mi"));

        i.PersonelAdSoyad = okuyucu.GetString(
            okuyucu.GetOrdinal("personel_ad_soyad"));

        i.DepartmanAdi = okuyucu.GetString(
            okuyucu.GetOrdinal("departman_ad"));

        return i;
    }

    public List<Izin> TumunuGetir(
    long kullaniciId,
    string? arama = null,
    string? departman = null,
    string? izinTipi = null,
    string? durum = null)
    {
        List<Izin> liste = new List<Izin>();

        string sql = @"
            SELECT
                i.izin_id,
                i.personel_id,
                i.izin_tipi,
                i.baslangic_tarihi,
                i.bitis_tarihi,
                i.gun_sayisi,
                i.aciklama,
                i.durum,
                i.created_date,
                i.updated_date,
                i.aktif_mi,
                p.ad + ' ' + p.soyad AS personel_ad_soyad,
                d.departman_ad
            FROM izin i
            INNER JOIN personel p
                ON i.personel_id = p.personel_id
                AND i.kullanici_id = p.kullanici_id
            INNER JOIN departman d
                ON p.departman_id = d.departman_id
                AND p.kullanici_id = d.kullanici_id
            WHERE i.kullanici_id = @kullaniciId
  AND i.aktif_mi = 1
  AND p.aktif_mi = 1
  AND (@arama IS NULL OR p.ad + ' ' + p.soyad LIKE '%' + @arama + '%')
  AND (@departman IS NULL OR d.departman_ad = @departman)
  AND (@izinTipi IS NULL OR i.izin_tipi = @izinTipi)
  AND (@durum IS NULL OR i.durum = @durum)
            ORDER BY i.created_date DESC";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);
            komut.Parameters.AddWithValue("@arama", (object?)arama ?? DBNull.Value);
            komut.Parameters.AddWithValue("@departman", (object?)departman ?? DBNull.Value);
            komut.Parameters.AddWithValue("@izinTipi", (object?)izinTipi ?? DBNull.Value);
            komut.Parameters.AddWithValue("@durum", (object?)durum ?? DBNull.Value);

            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    liste.Add(SatiriNesneyeCevir(okuyucu));
                }
            }
        }

        return liste;
    }

    public List<Izin> PasifleriGetir(long kullaniciId)
    {
        List<Izin> liste = new List<Izin>();

        string sql = @"
        SELECT
            i.izin_id,
            i.personel_id,
            i.izin_tipi,
            i.baslangic_tarihi,
            i.bitis_tarihi,
            i.gun_sayisi,
            i.aciklama,
            i.durum,
            i.created_date,
            i.updated_date,
            i.aktif_mi,
            p.ad + ' ' + p.soyad AS personel_ad_soyad,
            d.departman_ad
        FROM izin i
        INNER JOIN personel p
            ON i.personel_id = p.personel_id
            AND i.kullanici_id = p.kullanici_id
        INNER JOIN departman d
            ON p.departman_id = d.departman_id
            AND p.kullanici_id = d.kullanici_id
        WHERE i.kullanici_id = @kullaniciId
          AND i.aktif_mi = 0
        ORDER BY i.updated_date DESC";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    liste.Add(SatiriNesneyeCevir(okuyucu));
                }
            }
        }

        return liste;
    }

    public bool AktifYap(long id, long kullaniciId)
    {
        string sql = @"
        UPDATE i
        SET
            i.aktif_mi = 1,
            i.updated_date = @updatedDate
        FROM izin i
        WHERE i.izin_id = @id
          AND i.kullanici_id = @kullaniciId
          AND i.aktif_mi = 0
          AND EXISTS
          (
              SELECT 1
              FROM personel p
              WHERE p.personel_id = i.personel_id
                AND p.kullanici_id = @kullaniciId
                AND p.aktif_mi = 1
          )";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@updatedDate", DateTime.Now);
            komut.Parameters.AddWithValue("@id", id);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            return komut.ExecuteNonQuery() > 0;
        }
    }

    public Izin? IdIleGetir(long id, long kullaniciId)
    {
        Izin? sonuc = null;

        string sql = @"
            SELECT
                i.izin_id,
                i.personel_id,
                i.izin_tipi,
                i.baslangic_tarihi,
                i.bitis_tarihi,
                i.gun_sayisi,
                i.aciklama,
                i.durum,
                i.created_date,
                i.updated_date,
                i.aktif_mi,
                p.ad + ' ' + p.soyad AS personel_ad_soyad,
                d.departman_ad
            FROM izin i
            INNER JOIN personel p
                ON i.personel_id = p.personel_id
                AND i.kullanici_id = p.kullanici_id
            INNER JOIN departman d
                ON p.departman_id = d.departman_id
                AND p.kullanici_id = d.kullanici_id
            WHERE i.izin_id = @id
              AND i.kullanici_id = @kullaniciId
              AND i.aktif_mi = 1";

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
                }
            }
        }

        return sonuc;
    }

    public Izin? PasifIdIleGetir(long id, long kullaniciId)
    {
        Izin? sonuc = null;

        string sql = @"
        SELECT
            i.izin_id,
            i.personel_id,
            i.izin_tipi,
            i.baslangic_tarihi,
            i.bitis_tarihi,
            i.gun_sayisi,
            i.aciklama,
            i.durum,
            i.created_date,
            i.updated_date,
            i.aktif_mi,
            p.ad + ' ' + p.soyad AS personel_ad_soyad,
            d.departman_ad
        FROM izin i
        INNER JOIN personel p
            ON i.personel_id = p.personel_id
            AND i.kullanici_id = p.kullanici_id
        INNER JOIN departman d
            ON p.departman_id = d.departman_id
            AND p.kullanici_id = d.kullanici_id
        WHERE i.izin_id = @id
          AND i.kullanici_id = @kullaniciId
          AND i.aktif_mi = 0";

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
                }
            }
        }

        return sonuc;
    }

    public bool TarihAraligindaIzinVarMi(
        long personelId,
        DateTime baslangicTarihi,
        DateTime bitisTarihi,
        long kullaniciId,
        long? haricIzinId = null)
    {
        string sql = @"
        SELECT COUNT(1)
        FROM izin
        WHERE personel_id = @personelId
          AND kullanici_id = @kullaniciId
          AND aktif_mi = 1
          AND durum <> N'Reddedildi'
          AND baslangic_tarihi <= @bitisTarihi
          AND bitis_tarihi >= @baslangicTarihi
          AND (@haricIzinId IS NULL OR izin_id <> @haricIzinId)";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@personelId", personelId);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);
            komut.Parameters.AddWithValue("@baslangicTarihi", baslangicTarihi.Date);
            komut.Parameters.AddWithValue("@bitisTarihi", bitisTarihi.Date);
            komut.Parameters.AddWithValue(
                "@haricIzinId",
                (object?)haricIzinId ?? DBNull.Value);

            baglanti.Open();

            int sayi = Convert.ToInt32(komut.ExecuteScalar());

            return sayi > 0;
        }
    }

    public int AyrilmisYillikIzinGunSayisi(
    long personelId,
    long kullaniciId,
    int yil,
    long? haricIzinId = null)
    {
        string sql = @"
            SELECT ISNULL(SUM(gun_sayisi), 0)
            FROM izin
            WHERE personel_id = @personelId
              AND kullanici_id = @kullaniciId
              AND izin_tipi = N'Yıllık'
              AND durum IN (N'Beklemede', N'Onaylandı')
              AND aktif_mi = 1
              AND YEAR(baslangic_tarihi) = @yil
              AND (@haricIzinId IS NULL OR izin_id <> @haricIzinId)";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@personelId", personelId);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);
            komut.Parameters.AddWithValue("@yil", yil);
            komut.Parameters.AddWithValue(
                "@haricIzinId",
                (object?)haricIzinId ?? DBNull.Value);

            baglanti.Open();

            return Convert.ToInt32(komut.ExecuteScalar());
        }
    }

    public void Ekle(Izin izin, long kullaniciId)
    {
        string sql = @"
            INSERT INTO izin
            (
                kullanici_id,
                personel_id,
                izin_tipi,
                baslangic_tarihi,
                bitis_tarihi,
                gun_sayisi,
                aciklama,
                durum,
                created_date,
                updated_date,
                aktif_mi
            )
            SELECT
                @kullaniciId,
                p.personel_id,
                @izinTipi,
                @baslangicTarihi,
                @bitisTarihi,
                @gunSayisi,
                @aciklama,
                @durum,
                @createdDate,
                NULL,
                1
            FROM personel p
            WHERE p.personel_id = @personelId
              AND p.kullanici_id = @kullaniciId
              AND p.aktif_mi = 1";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);
            komut.Parameters.AddWithValue("@personelId", izin.PersonelId);
            komut.Parameters.AddWithValue("@izinTipi", izin.IzinTipi);
            komut.Parameters.AddWithValue("@baslangicTarihi", izin.BaslangicTarihi);
            komut.Parameters.AddWithValue("@bitisTarihi", izin.BitisTarihi);
            komut.Parameters.AddWithValue("@gunSayisi", izin.GunSayisi);
            komut.Parameters.AddWithValue("@aciklama", (object?)izin.Aciklama ?? DBNull.Value);
            komut.Parameters.AddWithValue("@durum", "Beklemede");
            komut.Parameters.AddWithValue("@createdDate", DateTime.Now);

            baglanti.Open();

            int etkilenenSatir = komut.ExecuteNonQuery();

            if (etkilenenSatir == 0)
            {
                throw new InvalidOperationException(
                    "Seçilen personel bulunamadı veya bu şirkete ait değil.");
            }
        }
    }

    public void Guncelle(Izin izin, long kullaniciId)
    {
        string sql = @"
    UPDATE i
    SET
        i.personel_id = p.personel_id,
        i.izin_tipi = @izinTipi,
        i.baslangic_tarihi = @baslangicTarihi,
        i.bitis_tarihi = @bitisTarihi,
        i.gun_sayisi = @gunSayisi,
        i.aciklama = @aciklama,
        i.updated_date = @updatedDate,
        i.durum = CASE
            WHEN i.durum = N'Onaylandı'
                 AND (
                     i.personel_id <> @personelId
                     OR i.izin_tipi <> @izinTipi
                     OR i.baslangic_tarihi <> @baslangicTarihi
                     OR i.bitis_tarihi <> @bitisTarihi
                     OR i.gun_sayisi <> @gunSayisi
                 )
            THEN N'Beklemede'
            ELSE i.durum
        END
    FROM izin i
    INNER JOIN personel p
        ON p.personel_id = @personelId
        AND p.kullanici_id = @kullaniciId
        AND p.aktif_mi = 1
    WHERE i.izin_id = @id
      AND i.kullanici_id = @kullaniciId
      AND i.aktif_mi = 1";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@personelId", izin.PersonelId);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);
            komut.Parameters.AddWithValue("@izinTipi", izin.IzinTipi);
            komut.Parameters.AddWithValue("@baslangicTarihi", izin.BaslangicTarihi);
            komut.Parameters.AddWithValue("@bitisTarihi", izin.BitisTarihi);
            komut.Parameters.AddWithValue("@gunSayisi", izin.GunSayisi);
            komut.Parameters.AddWithValue("@aciklama", (object?)izin.Aciklama ?? DBNull.Value);
            komut.Parameters.AddWithValue("@updatedDate", DateTime.Now);
            komut.Parameters.AddWithValue("@id", izin.IzinId);

            baglanti.Open();

            int etkilenenSatir = komut.ExecuteNonQuery();

            if (etkilenenSatir == 0)
            {
                throw new InvalidOperationException(
                    "İzin veya seçilen personel bulunamadı ya da bu şirkete ait değil.");
            }
        }
    }

    public void PasifYap(long id, long kullaniciId)
    {
        string sql = @"
            UPDATE izin
            SET
                aktif_mi = 0,
                updated_date = @updatedDate
            WHERE izin_id = @id
              AND kullanici_id = @kullaniciId
              AND aktif_mi = 1";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@updatedDate", DateTime.Now);
            komut.Parameters.AddWithValue("@id", id);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();
            komut.ExecuteNonQuery();
        }
    }

    public bool Onayla(long id, long kullaniciId)
    {
        string sql = @"
        UPDATE izin
        SET
            durum = N'Onaylandı',
            updated_date = @updatedDate
        WHERE izin_id = @id
          AND kullanici_id = @kullaniciId
          AND aktif_mi = 1
          AND durum = N'Beklemede'";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@updatedDate", DateTime.Now);
            komut.Parameters.AddWithValue("@id", id);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();
            return komut.ExecuteNonQuery() > 0;
        }
    }

    public bool Reddet(long id, long kullaniciId)
    {
        string sql = @"
        UPDATE izin
        SET
            durum = N'Reddedildi',
            updated_date = @updatedDate
        WHERE izin_id = @id
          AND kullanici_id = @kullaniciId
          AND aktif_mi = 1
          AND durum = N'Beklemede'";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@updatedDate", DateTime.Now);
            komut.Parameters.AddWithValue("@id", id);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();
            return komut.ExecuteNonQuery() > 0;
        }
    }

    public bool BeklemeyeAl(long id, long kullaniciId)
    {
        string sql = @"
        UPDATE izin
        SET
            durum = N'Beklemede',
            updated_date = @updatedDate
        WHERE izin_id = @id
          AND kullanici_id = @kullaniciId
          AND aktif_mi = 1
          AND durum IN (N'Onaylandı', N'Reddedildi')";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@updatedDate", DateTime.Now);
            komut.Parameters.AddWithValue("@id", id);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();
            return komut.ExecuteNonQuery() > 0;
        }
    }
}
