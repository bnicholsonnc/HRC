using HRC.Models;
using Microsoft.Data.Sqlite;
using System.IO;

namespace HRC.Services;

public class DatabaseService
{
    private readonly string _connectionString;

    public DatabaseService()
    {
        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "HRC");
        Directory.CreateDirectory(appData);
        var dbPath = Path.Combine(appData, "contacts.db");
        _connectionString = $"Data Source={dbPath}";
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Contacts (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                DateTimeUtc TEXT    NOT NULL,
                Callsign    TEXT    NOT NULL,
                Name        TEXT    NOT NULL DEFAULT '',
                FrequencyHz REAL    NOT NULL,
                Mode        TEXT    NOT NULL DEFAULT '',
                Band        TEXT    NOT NULL DEFAULT '',
                RstSent     TEXT    NOT NULL DEFAULT '',
                RstReceived TEXT    NOT NULL DEFAULT '',
                Notes       TEXT    NOT NULL DEFAULT ''
            )
            """;
        cmd.ExecuteNonQuery();
    }

    public void AddContact(Contact contact)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Contacts (DateTimeUtc, Callsign, Name, FrequencyHz, Mode, Band, RstSent, RstReceived, Notes)
            VALUES ($dt, $cs, $nm, $freq, $mode, $band, $rs, $rr, $notes)
            """;
        cmd.Parameters.AddWithValue("$dt", contact.DateTimeUtc.ToString("O"));
        cmd.Parameters.AddWithValue("$cs", contact.Callsign.ToUpperInvariant());
        cmd.Parameters.AddWithValue("$nm", contact.Name);
        cmd.Parameters.AddWithValue("$freq", contact.FrequencyHz);
        cmd.Parameters.AddWithValue("$mode", contact.Mode);
        cmd.Parameters.AddWithValue("$band", contact.Band);
        cmd.Parameters.AddWithValue("$rs", contact.RstSent);
        cmd.Parameters.AddWithValue("$rr", contact.RstReceived);
        cmd.Parameters.AddWithValue("$notes", contact.Notes);
        cmd.ExecuteNonQuery();
    }

    public void DeleteContact(int id)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Contacts WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public List<Contact> GetContacts(string? search = null)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();

        if (string.IsNullOrWhiteSpace(search))
        {
            cmd.CommandText = "SELECT * FROM Contacts ORDER BY DateTimeUtc DESC";
        }
        else
        {
            var q = $"%{search.Trim()}%";
            cmd.CommandText = """
                SELECT * FROM Contacts
                WHERE Callsign LIKE $q OR Name LIKE $q OR Mode LIKE $q OR Band LIKE $q OR Notes LIKE $q
                ORDER BY DateTimeUtc DESC
                """;
            cmd.Parameters.AddWithValue("$q", q);
        }

        var results = new List<Contact>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new Contact
            {
                Id = reader.GetInt32(0),
                DateTimeUtc = DateTime.Parse(reader.GetString(1)),
                Callsign = reader.GetString(2),
                Name = reader.GetString(3),
                FrequencyHz = reader.GetDouble(4),
                Mode = reader.GetString(5),
                Band = reader.GetString(6),
                RstSent = reader.GetString(7),
                RstReceived = reader.GetString(8),
                Notes = reader.GetString(9),
            });
        }
        return results;
    }

    public int ImportContacts(IEnumerable<Contact> contacts)
    {
        int count = 0;
        foreach (var c in contacts)
        {
            AddContact(c);
            count++;
        }
        return count;
    }

    public void ExportAdif(string filePath)
    {
        var contacts = GetContacts();
        using var writer = new StreamWriter(filePath);
        writer.WriteLine("HRC Ham Radio Companion export");
        writer.WriteLine("<ADIF_VER:5>3.1.4 <PROGRAMID:3>HRC <EOH>");
        foreach (var c in contacts)
        {
            string Write(string tag, string val) => $"<{tag}:{val.Length}>{val} ";
            writer.Write(Write("CALL", c.Callsign));
            writer.Write(Write("NAME", c.Name));
            writer.Write(Write("QSO_DATE", c.DateTimeUtc.ToString("yyyyMMdd")));
            writer.Write(Write("TIME_ON", c.DateTimeUtc.ToString("HHmm")));
            writer.Write(Write("FREQ", (c.FrequencyHz / 1_000_000).ToString("F6")));
            writer.Write(Write("MODE", c.Mode));
            writer.Write(Write("BAND", c.Band));
            writer.Write(Write("RST_SENT", c.RstSent));
            writer.Write(Write("RST_RCVD", c.RstReceived));
            if (!string.IsNullOrEmpty(c.Notes)) writer.Write(Write("COMMENT", c.Notes));
            writer.WriteLine("<EOR>");
        }
    }
}
