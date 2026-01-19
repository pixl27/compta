using Microsoft.Data.Sqlite;

namespace ComptaSquareWeb.Services
{
    public sealed class DatabaseService
    {
        private static readonly Lazy<DatabaseService> _instance = new(() => new DatabaseService());
        public static DatabaseService Instance => _instance.Value;

        private readonly string _connectionString;

        private DatabaseService()
        {
            var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "compta.db");
            _connectionString = $"Data Source={dbPath}";
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS ecritures (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    JournalCode TEXT NOT NULL,
                    PeriodeMois TEXT,
                    NumPiece TEXT,
                    Date TEXT,
                    Compte TEXT,
                    Tiers TEXT,
                    Libelle TEXT,
                    Debit REAL,
                    Credit REAL
                );

                CREATE TABLE IF NOT EXISTS comptes (
                    Code TEXT PRIMARY KEY,
                    Intitule TEXT NOT NULL,
                    Type TEXT DEFAULT 'G'
                );

                CREATE TABLE IF NOT EXISTS tiers (
                    Code TEXT PRIMARY KEY,
                    Nom TEXT NOT NULL,
                    Type TEXT DEFAULT 'F'
                );

                CREATE TABLE IF NOT EXISTS journaux (
                    Code TEXT PRIMARY KEY,
                    Libelle TEXT NOT NULL,
                    Type TEXT DEFAULT 'GE',
                    CompteBanque TEXT DEFAULT ''
                );
            ";
            command.ExecuteNonQuery();

            // Seed comptes
            SeedIfEmpty(connection, "comptes", @"
                INSERT INTO comptes (Code, Intitule, Type) VALUES 
                ('101000', 'Capital social', 'G'),
                ('401000', 'Fournisseurs', 'G'),
                ('411000', 'Clients', 'G'),
                ('512000', 'Banque', 'G'),
                ('530000', 'Caisse', 'G'),
                ('607000', 'Achats de marchandises', 'G'),
                ('707000', 'Ventes de marchandises', 'G'),
                ('445660', 'TVA déductible sur ABS', 'G'),
                ('445710', 'TVA collectée', 'G');
            ");

            // Seed tiers
            SeedIfEmpty(connection, "tiers", @"
                INSERT INTO tiers (Code, Nom, Type) VALUES 
                ('F001', 'ABC Fournitures', 'F'),
                ('F002', 'Bureau Plus SARL', 'F'),
                ('C001', 'Client Alpha', 'C'),
                ('C002', 'Société Beta', 'C');
            ");

            // Seed journaux
            SeedIfEmpty(connection, "journaux", @"
                INSERT INTO journaux (Code, Libelle, Type, CompteBanque) VALUES 
                ('BQ', 'Banque', 'BQ', '512000'),
                ('CA', 'Caisse', 'CA', '530000'),
                ('AC', 'Achats', 'AC', ''),
                ('VT', 'Ventes', 'VT', ''),
                ('OD', 'Opérations Diverses', 'OD', '');
            ");
        }

        private void SeedIfEmpty(SqliteConnection connection, string tableName, string insertSql)
        {
            var checkCmd = connection.CreateCommand();
            checkCmd.CommandText = $"SELECT COUNT(*) FROM {tableName}";
            var count = Convert.ToInt32(checkCmd.ExecuteScalar());
            
            if (count == 0)
            {
                var seedCmd = connection.CreateCommand();
                seedCmd.CommandText = insertSql;
                seedCmd.ExecuteNonQuery();
            }
        }

        // ===== ECRITURES =====
        public List<EcritureDto> GetEcritures(string journalCode)
        {
            var ecritures = new List<EcritureDto>();
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, JournalCode, PeriodeMois, NumPiece, Date, Compte, Tiers, Libelle, Debit, Credit FROM ecritures WHERE JournalCode = @journalCode ORDER BY Id";
            command.Parameters.AddWithValue("@journalCode", journalCode);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                ecritures.Add(new EcritureDto
                {
                    Id = reader.GetInt64(0),
                    JournalCode = reader.GetString(1),
                    PeriodeMois = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    NumPiece = reader.IsDBNull(3) ? "" : reader.GetString(3),
                    Date = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    Compte = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    Tiers = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    Libelle = reader.IsDBNull(7) ? "" : reader.GetString(7),
                    Debit = reader.IsDBNull(8) ? null : (decimal?)reader.GetDouble(8),
                    Credit = reader.IsDBNull(9) ? null : (decimal?)reader.GetDouble(9)
                });
            }
            return ecritures;
        }

        public long SaveEcriture(EcritureDto ecriture)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            if (ecriture.Id == 0)
            {
                command.CommandText = @"INSERT INTO ecritures (JournalCode, Date, Compte, Tiers, Libelle, Debit, Credit) 
                                        VALUES (@journalCode, @date, @compte, @tiers, @libelle, @debit, @credit);
                                        SELECT last_insert_rowid();";
            }
            else
            {
                command.CommandText = @"UPDATE ecritures SET JournalCode=@journalCode, Date=@date, Compte=@compte, Tiers=@tiers, Libelle=@libelle, Debit=@debit, Credit=@credit WHERE Id=@id;
                                        SELECT @id;";
                command.Parameters.AddWithValue("@id", ecriture.Id);
            }

            command.Parameters.AddWithValue("@journalCode", ecriture.JournalCode);
            command.Parameters.AddWithValue("@date", ecriture.Date ?? "");
            command.Parameters.AddWithValue("@compte", ecriture.Compte ?? "");
            command.Parameters.AddWithValue("@tiers", ecriture.Tiers ?? "");
            command.Parameters.AddWithValue("@libelle", ecriture.Libelle ?? "");
            command.Parameters.AddWithValue("@debit", ecriture.Debit.HasValue ? (object)ecriture.Debit.Value : DBNull.Value);
            command.Parameters.AddWithValue("@credit", ecriture.Credit.HasValue ? (object)ecriture.Credit.Value : DBNull.Value);

            return Convert.ToInt64(command.ExecuteScalar());
        }

        public void DeleteEcriture(long id)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM ecritures WHERE Id = @id";
            command.Parameters.AddWithValue("@id", id);
            command.ExecuteNonQuery();
        }

        // ===== JOURNAUX =====
        public List<JournalDto> GetJournaux()
        {
            var journaux = new List<JournalDto>();
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Code, Libelle, Type, CompteBanque FROM journaux ORDER BY Code";

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                journaux.Add(new JournalDto
                {
                    Code = reader.GetString(0),
                    Libelle = reader.GetString(1),
                    Type = reader.GetString(2),
                    CompteBanque = reader.IsDBNull(3) ? "" : reader.GetString(3)
                });
            }
            return journaux;
        }

        public void SaveJournal(JournalDto journal)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"INSERT OR REPLACE INTO journaux (Code, Libelle, Type, CompteBanque) VALUES (@code, @libelle, @type, @compteBanque)";
            command.Parameters.AddWithValue("@code", journal.Code);
            command.Parameters.AddWithValue("@libelle", journal.Libelle);
            command.Parameters.AddWithValue("@type", journal.Type);
            command.Parameters.AddWithValue("@compteBanque", journal.CompteBanque ?? "");
            command.ExecuteNonQuery();
        }

        public void DeleteJournal(string code)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM journaux WHERE Code = @code";
            command.Parameters.AddWithValue("@code", code);
            command.ExecuteNonQuery();
        }

        // ===== COMPTES =====
        public List<CompteDto> GetComptes()
        {
            var comptes = new List<CompteDto>();
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Code, Intitule, Type FROM comptes ORDER BY Code";

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                comptes.Add(new CompteDto
                {
                    Code = reader.GetString(0),
                    Intitule = reader.GetString(1),
                    Type = reader.GetString(2)
                });
            }
            return comptes;
        }

        // ===== TIERS =====
        public List<TiersDto> GetTiers()
        {
            var tiers = new List<TiersDto>();
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Code, Nom, Type FROM tiers ORDER BY Code";

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                tiers.Add(new TiersDto
                {
                    Code = reader.GetString(0),
                    Nom = reader.GetString(1),
                    Type = reader.GetString(2)
                });
            }
            return tiers;
        }
    }

    // ===== DTOs =====
    public class EcritureDto
    {
        public long Id { get; set; }
        public string JournalCode { get; set; } = "BQ";
        public string PeriodeMois { get; set; } = "";
        public string NumPiece { get; set; } = "";
        public string Date { get; set; } = "";
        public string Compte { get; set; } = "";
        public string? Tiers { get; set; }
        public string? Libelle { get; set; }
        public decimal? Debit { get; set; }
        public decimal? Credit { get; set; }
    }

    public class JournalDto
    {
        public string Code { get; set; } = "";
        public string Libelle { get; set; } = "";
        public string Type { get; set; } = "GE";
        public string CompteBanque { get; set; } = "";
        public string Display => $"{Code} - {Libelle}";
    }

    public class CompteDto
    {
        public string Code { get; set; } = "";
        public string Intitule { get; set; } = "";
        public string Type { get; set; } = "G";
        public string Display => $"{Code} - {Intitule}";
    }

    public class TiersDto
    {
        public string Code { get; set; } = "";
        public string Nom { get; set; } = "";
        public string Type { get; set; } = "F";
        public string Display => $"{Code} - {Nom}";
    }
}
