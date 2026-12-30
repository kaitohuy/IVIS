using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Data.Sqlite;

namespace IVIS.HMI.Services;

public sealed record InspectionLogRow(
    long Id,
    string Timestamp,
    string RecipeId,
    string ImageName,
    string Status,
    int DefectCount,
    double CycleTimeMs,
    string NgImagePath
);

public sealed class DatabaseService
{
    private readonly string _connectionString;

    public DatabaseService(string dbPath)
    {
        var dir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        _connectionString = $"Data Source={dbPath}";
        Initialize();
    }

    private void Initialize()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS inspection_logs (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                timestamp TEXT NOT NULL,
                recipe_id TEXT NOT NULL,
                image_name TEXT NOT NULL,
                status TEXT NOT NULL,
                defect_count INTEGER NOT NULL,
                cycle_time_ms REAL NOT NULL,
                ng_image_path TEXT NOT NULL DEFAULT ''
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public void InsertLog(
        string recipeId,
        string imageName,
        string status,
        int defectCount,
        double cycleTimeMs,
        string ngImagePath = "")
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO inspection_logs (timestamp, recipe_id, image_name, status, defect_count, cycle_time_ms, ng_image_path)
            VALUES ($ts, $recipe, $img, $status, $defects, $cycle, $ngPath);
            """;
        cmd.Parameters.AddWithValue("$ts", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$recipe", recipeId);
        cmd.Parameters.AddWithValue("$img", imageName);
        cmd.Parameters.AddWithValue("$status", status);
        cmd.Parameters.AddWithValue("$defects", defectCount);
        cmd.Parameters.AddWithValue("$cycle", Math.Round(cycleTimeMs, 2));
        cmd.Parameters.AddWithValue("$ngPath", ngImagePath);
        cmd.ExecuteNonQuery();
    }

    public List<InspectionLogRow> GetRecentLogs(int limit = 50)
    {
        var rows = new List<InspectionLogRow>();
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, timestamp, recipe_id, image_name, status, defect_count, cycle_time_ms, ng_image_path
            FROM inspection_logs
            ORDER BY id DESC
            LIMIT $limit;
            """;
        cmd.Parameters.AddWithValue("$limit", limit);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new InspectionLogRow(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetInt32(5),
                reader.GetDouble(6),
                reader.GetString(7)
            ));
        }
        return rows;
    }

    public int ExportToCsv(string csvPath)
    {
        var rows = GetRecentLogs(10000);
        var sb = new StringBuilder();
        sb.AppendLine("id,timestamp,recipe_id,image_name,status,defect_count,cycle_time_ms,ng_image_path");

        foreach (var r in rows)
        {
            var safeImg = r.ImageName.Replace("\"", "\"\"");
            var safeNg = r.NgImagePath.Replace("\"", "\"\"");
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "{0},\"{1}\",\"{2}\",\"{3}\",{4},{5},{6:F2},\"{7}\"",
                r.Id, r.Timestamp, r.RecipeId, safeImg, r.Status, r.DefectCount, r.CycleTimeMs, safeNg));
        }

        File.WriteAllText(csvPath, sb.ToString(), Encoding.UTF8);
        return rows.Count;
    }
}
