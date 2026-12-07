
using Microsoft.Data.SqlClient;
using HR.Models;

namespace HR.Data;

public class DepartmanRepository
{
    private readonly string _baglantiMetni;

    public DepartmanRepository(IConfiguration configuration)
    {
        _baglantiMetni = configuration.GetConnectionString("HRDb")!;
    }

    private Departman SatiriNesneyeCevir(SqlDataReader okuyucu)
    {
        Departman d = new Departman();

        d.DepartmanId = okuyucu.GetInt64(okuyucu.GetOrdinal("departman_id"));
        d.DepartmanAd = okuyucu.GetString(okuyucu.GetOrdinal("departman_ad"));
        d.CreatedDate = okuyucu.GetDateTime(okuyucu.GetOrdinal("created_date"));
        d.AktifMi = okuyucu.GetBoolean(okuyucu.GetOrdinal("aktif_mi"));

        int aciklamaSutun = okuyucu.GetOrdinal("aciklama");
        d.Aciklama = okuyucu.IsDBNull(aciklamaSutun)
            ? null
            : okuyucu.GetString(aciklamaSutun);

        int guncellemeSutun = okuyucu.GetOrdinal("updated_date");
        d.UpdatedDate = okuyucu.IsDBNull(guncellemeSutun)
            ? null
            : okuyucu.GetDateTime(guncellemeSutun);

        return d;
    }

    public List<Departman> TumunuGetir(
    long kullaniciId,
    string? arama = null)
    {
        List<Departman> liste = new List<Departman>();

        string sql = @"
            SELECT
                d.departman_id,
                d.departman_ad,
                d.aciklama,
                d.created_date,
                d.updated_date,
                d.aktif_mi,
                COUNT(p.personel_id) AS personel_sayisi
            FROM departman d
            LEFT JOIN personel p
                ON d.departman_id = p.departman_id
                AND p.kullanici_id = d.kullanici_id
                AND p.aktif_mi = 1
            WHERE d.kullanici_id = @kullaniciId
    AND d.aktif_mi = 1
    AND (@arama IS NULL OR d.departman_ad LIKE '%' + @arama + '%')
            GROUP BY
                d.departman_id,
                d.departman_ad,
                d.aciklama,
                d.created_date,
                d.updated_date,
                d.aktif_mi
            ORDER BY d.departman_ad";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);
            komut.Parameters.AddWithValue(
    "@arama",
    (object?)arama ?? DBNull.Value);
            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    Departman d = SatiriNesneyeCevir(okuyucu);
                    d.PersonelSayisi = okuyucu.GetInt32(
                        okuyucu.GetOrdinal("personel_sayisi"));

                    liste.Add(d);
                }
            }
        }

        return liste;
    }

    public Departman? IdIleGetir(long id, long kullaniciId)
    {
        Departman? sonuc = null;

        string sql = @"
            SELECT departman_id, departman_ad, aciklama,
                   created_date, updated_date, aktif_mi
            FROM departman
            WHERE departman_id = @id
                AND kullanici_id = @kullaniciId
                AND aktif_mi = 1";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@id", id);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                if (okuyucu.Read())
                    sonuc = SatiriNesneyeCevir(okuyucu);
            }
        }

        return sonuc;
    }

    public void Ekle(Departman departman, long kullaniciId)
    {
        string sql = @"
            INSERT INTO departman
                (kullanici_id, departman_ad, aciklama)
            VALUES
                (@kullaniciId, @ad, @aciklama)";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);
            komut.Parameters.AddWithValue("@ad", departman.DepartmanAd);
            komut.Parameters.AddWithValue("@aciklama",
                (object?)departman.Aciklama ?? DBNull.Value);

            baglanti.Open();
            komut.ExecuteNonQuery();
        }
    }

    public bool Guncelle(Departman departman, long kullaniciId)
    {
        string sql = @"
    UPDATE departman
    SET departman_ad = @ad,
        aciklama = @aciklama,
        updated_date = GETDATE()
    WHERE departman_id = @id
        AND kullanici_id = @kullaniciId
        AND aktif_mi = 1";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@ad", departman.DepartmanAd);
            komut.Parameters.AddWithValue("@aciklama",
                (object?)departman.Aciklama ?? DBNull.Value);
            komut.Parameters.AddWithValue("@id", departman.DepartmanId);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            return komut.ExecuteNonQuery() > 0;
        }
    }

    public void PasifYap(long id, long kullaniciId)
    {
        string sql = @"
            UPDATE departman
            SET aktif_mi = 0,
                updated_date = GETDATE()
            WHERE departman_id = @id
                AND kullanici_id = @kullaniciId";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@id", id);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();
            komut.ExecuteNonQuery();
        }
    }

    public int AktifPersonelSayisi(long departmanId, long kullaniciId)
    {
        string sql = @"
            SELECT COUNT(*)
            FROM personel
            WHERE departman_id = @id
                AND kullanici_id = @kullaniciId
                AND aktif_mi = 1";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@id", departmanId);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();
            return Convert.ToInt32(komut.ExecuteScalar());
        }
    }

    public List<Departman> PasifleriGetir(long kullaniciId)
    {
        List<Departman> liste = new List<Departman>();

        string sql = @"
        SELECT
            d.departman_id,
            d.departman_ad,
            d.aciklama,
            d.created_date,
            d.updated_date,
            d.aktif_mi,
            COUNT(p.personel_id) AS personel_sayisi
        FROM departman d
        LEFT JOIN personel p
            ON d.departman_id = p.departman_id
            AND p.kullanici_id = d.kullanici_id
            AND p.aktif_mi = 1
        WHERE d.kullanici_id = @kullaniciId
            AND d.aktif_mi = 0
        GROUP BY
            d.departman_id,
            d.departman_ad,
            d.aciklama,
            d.created_date,
            d.updated_date,
            d.aktif_mi
        ORDER BY d.departman_ad";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();

            using (SqlDataReader okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    Departman d = SatiriNesneyeCevir(okuyucu);

                    d.PersonelSayisi = okuyucu.GetInt32(
                        okuyucu.GetOrdinal("personel_sayisi"));

                    liste.Add(d);
                }
            }
        }

        return liste;
    }

    public void AktifYap(long id, long kullaniciId)
    {
        string sql = @"
        UPDATE departman
        SET aktif_mi = 1,
            updated_date = GETDATE()
        WHERE departman_id = @id
            AND kullanici_id = @kullaniciId
            AND aktif_mi = 0";

        using (SqlConnection baglanti = new SqlConnection(_baglantiMetni))
        using (SqlCommand komut = new SqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("@id", id);
            komut.Parameters.AddWithValue("@kullaniciId", kullaniciId);

            baglanti.Open();
            komut.ExecuteNonQuery();
        }
    }
}
