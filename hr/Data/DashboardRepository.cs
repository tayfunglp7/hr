
using Microsoft.Data.SqlClient;
using HR.Models;

namespace HR.Data;

public class DashboardRepository
{
    private readonly string _baglantiMetni;

    public DashboardRepository(IConfiguration configuration)
    {
        _baglantiMetni =
            configuration.GetConnectionString("HRDb")!;
    }

    public int ToplamPersonelSayisi(long kullaniciId)
    {
        string sql = @"
            SELECT COUNT(*)
            FROM personel
            WHERE aktif_mi = 1
              AND kullanici_id = @kullaniciId";

        using (SqlConnection baglanti =
               new SqlConnection(_baglantiMetni))
        using (SqlCommand komut =
               new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            return Convert.ToInt32(komut.ExecuteScalar());
        }
    }

    public int BekleyenIzinSayisi(long kullaniciId)
    {
        string sql = @"
    SELECT COUNT(*)
    FROM izin i
    INNER JOIN personel p
        ON i.personel_id = p.personel_id
        AND i.kullanici_id = p.kullanici_id
    WHERE i.aktif_mi = 1
      AND p.aktif_mi = 1
      AND i.durum = N'Beklemede'
      AND i.kullanici_id = @kullaniciId";

        using (SqlConnection baglanti =
               new SqlConnection(_baglantiMetni))
        using (SqlCommand komut =
               new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            return Convert.ToInt32(komut.ExecuteScalar());
        }
    }

    public List<DashboardDepartman> DepartmanDagilimi(long kullaniciId)
    {
        List<DashboardDepartman> liste =
            new List<DashboardDepartman>();

        string sql = @"
            SELECT
                d.departman_ad,
                COUNT(p.personel_id) AS personel_sayisi
            FROM departman d

            LEFT JOIN personel p
                ON d.departman_id = p.departman_id
                AND p.kullanici_id = d.kullanici_id
                AND p.aktif_mi = 1

            WHERE d.aktif_mi = 1
              AND d.kullanici_id = @kullaniciId

            GROUP BY
                d.departman_id,
                d.departman_ad

            ORDER BY
                COUNT(p.personel_id) DESC";

        using (SqlConnection baglanti =
               new SqlConnection(_baglantiMetni))
        using (SqlCommand komut =
               new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    DashboardDepartman departman =
                        new DashboardDepartman();

                    departman.DepartmanAdi =
                        okuyucu.GetString(
                            okuyucu.GetOrdinal("departman_ad"));

                    departman.PersonelSayisi =
                        okuyucu.GetInt32(
                            okuyucu.GetOrdinal("personel_sayisi"));

                    liste.Add(departman);
                }
            }
        }

        return liste;
    }

    public List<DashboardBekleyenIzin> SonBesBekleyenIzin(long kullaniciId)
    {
        List<DashboardBekleyenIzin> liste =
            new List<DashboardBekleyenIzin>();

        string sql = @"
            SELECT TOP 5
                i.izin_id,
                p.ad + ' ' + p.soyad AS personel_ad_soyad,
                d.departman_ad,
                i.izin_tipi,
                i.baslangic_tarihi,
                i.bitis_tarihi,
                i.gun_sayisi,
                i.created_date

            FROM izin i

            INNER JOIN personel p
                ON i.personel_id = p.personel_id
                AND i.kullanici_id = p.kullanici_id

            INNER JOIN departman d
                ON p.departman_id = d.departman_id
                AND p.kullanici_id = d.kullanici_id

            WHERE i.aktif_mi = 1
  AND p.aktif_mi = 1
  AND i.durum = N'Beklemede'
  AND i.kullanici_id = @kullaniciId

            ORDER BY i.created_date DESC";

        using (SqlConnection baglanti =
               new SqlConnection(_baglantiMetni))
        using (SqlCommand komut =
               new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    DashboardBekleyenIzin izin =
                        new DashboardBekleyenIzin();

                    izin.IzinId =
                        okuyucu.GetInt64(
                            okuyucu.GetOrdinal("izin_id"));

                    izin.PersonelAdSoyad =
                        okuyucu.GetString(
                            okuyucu.GetOrdinal("personel_ad_soyad"));

                    izin.DepartmanAdi =
                        okuyucu.GetString(
                            okuyucu.GetOrdinal("departman_ad"));

                    izin.IzinTipi =
                        okuyucu.GetString(
                            okuyucu.GetOrdinal("izin_tipi"));

                    izin.BaslangicTarihi =
                        okuyucu.GetDateTime(
                            okuyucu.GetOrdinal("baslangic_tarihi"));

                    izin.BitisTarihi =
                        okuyucu.GetDateTime(
                            okuyucu.GetOrdinal("bitis_tarihi"));

                    izin.GunSayisi =
                        okuyucu.GetInt32(
                            okuyucu.GetOrdinal("gun_sayisi"));

                    izin.CreatedDate =
                        okuyucu.GetDateTime(
                            okuyucu.GetOrdinal("created_date"));

                    liste.Add(izin);
                }
            }
        }

        return liste;
    }

    public int ToplamDepartmanSayisi(long kullaniciId)
    {
        string sql = @"
            SELECT COUNT(*)
            FROM departman
            WHERE aktif_mi = 1
              AND kullanici_id = @kullaniciId";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            return Convert.ToInt32(komut.ExecuteScalar());
        }
    }

    public int BugunIzindeOlanPersonelSayisi(long kullaniciId)
    {
        string sql = @"
            SELECT COUNT(DISTINCT i.personel_id)
            FROM izin i
            INNER JOIN personel p
                ON i.personel_id = p.personel_id
                AND i.kullanici_id = p.kullanici_id
            WHERE i.aktif_mi = 1
              AND i.durum = N'Onaylandı'
              AND p.aktif_mi = 1
              AND i.kullanici_id = @kullaniciId
              AND CAST(i.baslangic_tarihi AS date) <= CAST(GETDATE() AS date)
              AND CAST(i.bitis_tarihi AS date) >= CAST(GETDATE() AS date)";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            return Convert.ToInt32(komut.ExecuteScalar());
        }
    }

    public List<DashboardIzindeOlanPersonel> BugunIzindeOlanPersoneller(
        long kullaniciId)
    {
        List<DashboardIzindeOlanPersonel> liste =
            new List<DashboardIzindeOlanPersonel>();

        string sql = @"
            SELECT
                p.ad + ' ' + p.soyad AS personel_ad_soyad,
                d.departman_ad,
                i.izin_tipi,
                i.baslangic_tarihi,
                i.bitis_tarihi,
                i.gun_sayisi
            FROM izin i
            INNER JOIN personel p
                ON i.personel_id = p.personel_id
                AND i.kullanici_id = p.kullanici_id
            INNER JOIN departman d
                ON p.departman_id = d.departman_id
                AND p.kullanici_id = d.kullanici_id
            WHERE i.aktif_mi = 1
              AND i.durum = N'Onaylandı'
              AND p.aktif_mi = 1
              AND d.aktif_mi = 1
              AND i.kullanici_id = @kullaniciId
              AND CAST(i.baslangic_tarihi AS date) <= CAST(GETDATE() AS date)
              AND CAST(i.bitis_tarihi AS date) >= CAST(GETDATE() AS date)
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
                    DashboardIzindeOlanPersonel personel =
                        new DashboardIzindeOlanPersonel();

                    personel.PersonelAdSoyad =
                        okuyucu.GetString(
                            okuyucu.GetOrdinal("personel_ad_soyad"));

                    personel.DepartmanAdi =
                        okuyucu.GetString(
                            okuyucu.GetOrdinal("departman_ad"));

                    personel.IzinTipi =
                        okuyucu.GetString(
                            okuyucu.GetOrdinal("izin_tipi"));

                    personel.BaslangicTarihi =
                        okuyucu.GetDateTime(
                            okuyucu.GetOrdinal("baslangic_tarihi"));

                    personel.BitisTarihi =
                        okuyucu.GetDateTime(
                            okuyucu.GetOrdinal("bitis_tarihi"));

                    personel.GunSayisi =
                        okuyucu.GetInt32(
                            okuyucu.GetOrdinal("gun_sayisi"));

                    liste.Add(personel);
                }
            }
        }

        return liste;
    }

}
