using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Diagnostics;
using CampusQ.MVP.Models;

namespace CampusQ.MVP.Data
{
    public class QueueRepository
    {
        private readonly string _conn;
        public QueueRepository(string connectionString)
        {
            _conn = connectionString;
        }

        public void Add(QueueEntry entry)
        {
            string lName = entry.LastName?.Trim() ?? "";
            string fName = entry.FirstName?.Trim() ?? "";
            string mName = entry.MiddleName?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(lName) && string.IsNullOrWhiteSpace(fName) && string.IsNullOrWhiteSpace(mName))
            {
                if (!string.IsNullOrWhiteSpace(entry.Name))
                {
                    var name = entry.Name.Trim();

                    if (name.Contains(","))
                    {
                        var parts = name.Split(new[] { ',' }, 2);
                        lName = parts[0].Trim();
                        var rest = parts.Length > 1 ? parts[1].Trim() : "";
                        var tokens = rest.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (tokens.Length > 0) fName = tokens[0].Trim();
                        if (tokens.Length > 1) mName = string.Join(" ", tokens.Skip(1));
                    }
                    else
                    {
                        var tokens = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (tokens.Length == 1)
                        {
                            fName = tokens[0].Trim();
                        }
                        else if (tokens.Length == 2)
                        {
                            fName = tokens[0].Trim();
                            lName = tokens[1].Trim();
                        }
                        else
                        {
                            fName = tokens[0].Trim();
                            lName = tokens[^1].Trim();
                            if (tokens.Length > 2)
                            {
                                mName = string.Join(" ", tokens.Skip(1).Take(tokens.Length - 2));
                            }
                        }
                    }
                }
            }

            lName ??= "";
            fName ??= "";
            mName ??= "";

            using var conn = new SqlConnection(_conn);
            conn.Open();

            using var tran = conn.BeginTransaction(IsolationLevel.Serializable);
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tran;

            // Compute next sequence per Service + Purpose (so numbering is per-purpose)
            cmd.CommandText = "SELECT ISNULL(MAX(ServiceTicketNumber), 0) + 1 FROM dbo.Queue WHERE Service = @s AND Purpose = @p";
            cmd.Parameters.AddWithValue("@s", entry.Service ?? "");
            cmd.Parameters.AddWithValue("@p", entry.Purpose ?? "");
            var nextServiceNumber = Convert.ToInt32(cmd.ExecuteScalar() ?? 1);

            cmd.Parameters.Clear();
            cmd.CommandText = "INSERT INTO dbo.Queue (ServiceTicketNumber, lName, fName, MName, YearLevel, Purpose, Service, TimeAdded) VALUES (@stn, @ln, @fn, @mn, @y, @p, @s, @t); SELECT CAST(SCOPE_IDENTITY() as int);";
            cmd.Parameters.AddWithValue("@stn", nextServiceNumber);
            cmd.Parameters.AddWithValue("@ln", lName);
            cmd.Parameters.AddWithValue("@fn", fName);
            cmd.Parameters.AddWithValue("@mn", mName);
            cmd.Parameters.AddWithValue("@y", entry.YearLevel);
            cmd.Parameters.AddWithValue("@p", entry.Purpose ?? "");
            cmd.Parameters.AddWithValue("@s", entry.Service ?? "");
            cmd.Parameters.AddWithValue("@t", entry.TimeAdded);
            var id = cmd.ExecuteScalar();
            if (id != null && int.TryParse(id.ToString(), out var ticket))
                entry.TicketNumber = ticket;

            entry.ServiceTicketNumber = nextServiceNumber;

            tran.Commit();

            entry.LastName = lName;
            entry.FirstName = fName;
            entry.MiddleName = mName;
        }

        public List<QueueEntry> GetAll()
        {
            var list = new List<QueueEntry>();
            using var conn = new SqlConnection(_conn);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT TicketNumber, ServiceTicketNumber, lName, fName, MName, YearLevel, Purpose, Service, TimeAdded FROM dbo.Queue ORDER BY TicketNumber";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var lName = reader.IsDBNull(2) ? "" : reader.GetString(2);
                var fName = reader.IsDBNull(3) ? "" : reader.GetString(3);
                var mName = reader.IsDBNull(4) ? "" : reader.GetString(4);

                var entry = new QueueEntry
                {
                    TicketNumber = reader.GetInt32(0),
                    ServiceTicketNumber = reader.IsDBNull(1) ? 0 : reader.GetInt32(1),
                    LastName = lName,
                    FirstName = fName,
                    MiddleName = mName,
                    YearLevel = reader.GetInt32(5),
                    Purpose = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    Service = reader.IsDBNull(7) ? "" : reader.GetString(7),
                    TimeAdded = reader.GetDateTime(8)
                };

                list.Add(entry);
            }

            Debug.WriteLine($"QueueRepository.GetAll returned {list.Count} rows from database.");

            return list;
        }

        /// <summary>
        /// Read historical (served/archived) queue rows from dbo.QueueHistory and return as DTOs for admin UI.
        /// </summary>
        public List<QueuePersistDto> GetHistoryAll()
        {
            var list = new List<QueuePersistDto>();
            using var conn = new SqlConnection(_conn);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT TicketNumber, ServiceTicketNumber, lName, fName, MName, YearLevel, Purpose, Service, TimeAdded, ServedAt FROM dbo.QueueHistory ORDER BY TicketNumber";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var lName = reader.IsDBNull(2) ? "" : reader.GetString(2);
                var fName = reader.IsDBNull(3) ? "" : reader.GetString(3);
                var mName = reader.IsDBNull(4) ? "" : reader.GetString(4);

                var dto = new QueuePersistDto
                {
                    TicketNumber = reader.GetInt32(0),
                    ServiceTicketNumber = reader.IsDBNull(1) ? 0 : reader.GetInt32(1),
                    FirstName = fName,
                    MiddleName = mName,
                    LastName = lName,
                    YearLevel = reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
                    Purpose = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    Service = reader.IsDBNull(7) ? "" : reader.GetString(7),
                    TimeAdded = reader.IsDBNull(8) ? DateTime.MinValue : reader.GetDateTime(8)
                };

                list.Add(dto);
            }

            Debug.WriteLine($"QueueRepository.GetHistoryAll returned {list.Count} rows from database.");

            return list;
        }

        public void Remove(int ticketNumber)
        {
            using var conn = new SqlConnection(_conn);
            conn.Open();
            using var cmd = conn.CreateCommand();
            // Archive the row into QueueHistory before deleting so admin can review served entries later
            cmd.CommandText = @"INSERT INTO dbo.QueueHistory (TicketNumber, ServiceTicketNumber, lName, fName, MName, YearLevel, Purpose, Service, TimeAdded, ServedAt)
SELECT TicketNumber, ServiceTicketNumber, lName, fName, MName, YearLevel, Purpose, Service, TimeAdded, @servedAt FROM dbo.Queue WHERE TicketNumber = @t;
DELETE FROM dbo.Queue WHERE TicketNumber = @t;";
            cmd.Parameters.AddWithValue("@t", ticketNumber);
            cmd.Parameters.AddWithValue("@servedAt", DateTime.Now);
            cmd.ExecuteNonQuery();
        }

        public void ClearAll()
        {
            using var conn = new SqlConnection(_conn);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM dbo.Queue";
            cmd.ExecuteNonQuery();
            cmd.CommandText = "DBCC CHECKIDENT ('dbo.Queue', RESEED, 0);";
            cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// Remove all rows from the history table (dbo.QueueHistory).
        /// </summary>
        public void ClearHistory()
        {
            using var conn = new SqlConnection(_conn);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM dbo.QueueHistory";
            cmd.ExecuteNonQuery();
        }
    }
}