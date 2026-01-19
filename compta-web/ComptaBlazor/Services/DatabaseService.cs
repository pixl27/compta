using Npgsql;
using ComptaBlazor.Shared;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting; // For IWebHostEnvironment

namespace ComptaBlazor.Services
{
    public sealed class DatabaseService : IDatabaseService
    {
        // Removed Singleton - now using DI with scoped/singleton registration in Program.cs
        private readonly string _connectionString;
        private readonly IWebHostEnvironment _env;

        public DatabaseService(string connectionString, IWebHostEnvironment env)
        {
            _connectionString = connectionString;
            _env = env;
            InitializeDatabase();
        }

        // Removed static Instance property as we are using DI now

        private void InitializeDatabase()
        {
            using var connection = new NpgsqlConnection(_connectionString);
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS ecritures (
                    Id SERIAL PRIMARY KEY,
                    SocieteCode VARCHAR(4),
                    JournalCode TEXT NOT NULL,
                    PeriodeMois TEXT,
                    NumPiece TEXT,
                    Date DATE,
                    Compte TEXT,
                    Tiers TEXT,
                    Libelle TEXT,
                    Debit NUMERIC(15,2),
                    Credit NUMERIC(15,2)
                );


                CREATE TABLE IF NOT EXISTS comptes (
                    Code TEXT NOT NULL,
                    SocieteCode VARCHAR(4) NOT NULL,
                    Intitule TEXT NOT NULL,
                    Type TEXT DEFAULT 'G',
                    PRIMARY KEY (Code, SocieteCode)
                );

                CREATE TABLE IF NOT EXISTS tiers (
                    Code TEXT NOT NULL,
                    SocieteCode VARCHAR(4) NOT NULL,
                    Nom TEXT NOT NULL,
                    Type TEXT DEFAULT 'F',
                    PRIMARY KEY (Code, SocieteCode)
                );

                CREATE TABLE IF NOT EXISTS journaux (
                    Code TEXT NOT NULL,
                    SocieteCode VARCHAR(4) NOT NULL,
                    Libelle TEXT NOT NULL,
                    Type TEXT DEFAULT 'GE',
                    CompteBanque TEXT DEFAULT '',
                    PRIMARY KEY (Code, SocieteCode)
                );

                CREATE TABLE IF NOT EXISTS brouillard_headers (
                    Id SERIAL PRIMARY KEY,
                    SocieteCode VARCHAR(4),
                    JournalCode TEXT NOT NULL,
                    Libelle TEXT,
                    CreatedBy TEXT,
                    CreatedAt TIMESTAMP NOT NULL,
                    UpdatedAt TIMESTAMP NOT NULL
                );

                CREATE TABLE IF NOT EXISTS brouillard (
                    Id SERIAL PRIMARY KEY,
                    HeaderId INTEGER NOT NULL REFERENCES brouillard_headers(Id) ON DELETE CASCADE,
                    RowIndex INTEGER,
                    Date DATE,
                    Compte TEXT,
                    Tiers TEXT,
                    NumPiece TEXT,
                    RefDate DATE,
                    Libelle TEXT,
                    Debit NUMERIC(15,2),
                    Credit NUMERIC(15,2)
                );
            ";
            command.ExecuteNonQuery();

            // Migrations
            command.CommandText = "ALTER TABLE ecritures ADD COLUMN IF NOT EXISTS DatePiece DATE;";
            command.ExecuteNonQuery();

            command.CommandText = "ALTER TABLE brouillard ADD COLUMN IF NOT EXISTS NumPiece TEXT;";
            command.ExecuteNonQuery();

            command.CommandText = "ALTER TABLE brouillard ADD COLUMN IF NOT EXISTS DatePiece DATE;";
            command.ExecuteNonQuery();

            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS societes (
                    Code VARCHAR(4) PRIMARY KEY,
                    Nom TEXT NOT NULL,
                    Password TEXT,
                    CreatedAt TIMESTAMP NOT NULL,
                    CreatedBy TEXT
                );

                CREATE TABLE IF NOT EXISTS utilisateurs (
                    Username TEXT PRIMARY KEY,
                    CreatedAt TIMESTAMP NOT NULL
                );

                CREATE TABLE IF NOT EXISTS user_societe_access (
                    Username TEXT REFERENCES utilisateurs(Username) ON DELETE CASCADE,
                    SocieteCode VARCHAR(4) REFERENCES societes(Code) ON DELETE CASCADE,
                    PRIMARY KEY (Username, SocieteCode)
                );

                -- Migration: Add columns if they don't exist
                DO $$ 
                BEGIN 
                    -- Ecritures
                    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='ecritures' AND column_name='societecode') THEN
                        ALTER TABLE ecritures ADD COLUMN SocieteCode VARCHAR(4);
                    END IF;
                    -- Comptes
                    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='comptes' AND column_name='societecode') THEN
                        ALTER TABLE comptes ADD COLUMN SocieteCode VARCHAR(4);
                    END IF;
                    -- Journaux
                    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='journaux' AND column_name='societecode') THEN
                        ALTER TABLE journaux ADD COLUMN SocieteCode VARCHAR(4);
                    END IF;
                    -- Tiers
                    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='tiers' AND column_name='societecode') THEN
                        ALTER TABLE tiers ADD COLUMN SocieteCode VARCHAR(4);
                    END IF;
                    -- Brouillard Headers
                    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='brouillard_headers' AND column_name='societecode') THEN
                        ALTER TABLE brouillard_headers ADD COLUMN SocieteCode VARCHAR(4);
                    END IF;
                    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='brouillard_headers' AND column_name='createdby') THEN
                        ALTER TABLE brouillard_headers ADD COLUMN CreatedBy TEXT;
                    END IF;
                END $$;

                -- Migration: Fix Primary Keys for Multi-Tenancy (Idempotent)
                DO $$ 
                BEGIN 
                    -- Update NULL SocieteCodes to default before altering PK
                    UPDATE comptes SET SocieteCode = '0000' WHERE SocieteCode IS NULL;
                    UPDATE journaux SET SocieteCode = '0000' WHERE SocieteCode IS NULL;
                    UPDATE tiers SET SocieteCode = '0000' WHERE SocieteCode IS NULL;

                    -- Alter Journaux PK
                    IF EXISTS (SELECT 1 FROM information_schema.table_constraints WHERE constraint_name='journaux_pkey' AND table_name='journaux') THEN
                        -- Check if PK is composite (heuristic: if not, drop it)
                        -- For simplicity in this script, we drop and recreate if getting conflicts, but let's just force it for now
                        -- We assume if societecode exists, we want it in PK.
                        BEGIN
                            ALTER TABLE journaux DROP CONSTRAINT journaux_pkey;
                            ALTER TABLE journaux ADD PRIMARY KEY (Code, SocieteCode);
                        EXCEPTION WHEN OTHERS THEN 
                            NULL; -- Ignore if already correct or fails
                        END;
                    END IF;

                    -- Alter Comptes PK
                    IF EXISTS (SELECT 1 FROM information_schema.table_constraints WHERE constraint_name='comptes_pkey' AND table_name='comptes') THEN
                        BEGIN
                            ALTER TABLE comptes DROP CONSTRAINT comptes_pkey;
                            ALTER TABLE comptes ADD PRIMARY KEY (Code, SocieteCode);
                        EXCEPTION WHEN OTHERS THEN NULL; END;
                    END IF;

                    -- Alter Tiers PK
                    IF EXISTS (SELECT 1 FROM information_schema.table_constraints WHERE constraint_name='tiers_pkey' AND table_name='tiers') THEN
                        BEGIN
                            ALTER TABLE tiers DROP CONSTRAINT tiers_pkey;
                            ALTER TABLE tiers ADD PRIMARY KEY (Code, SocieteCode);
                        EXCEPTION WHEN OTHERS THEN NULL; END;
                    END IF;
                END $$;
            ";
            command.ExecuteNonQuery();

        }

        public async Task ResetDatabase()
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            
            // Drop all tables
            using var dropCmd = connection.CreateCommand();
            dropCmd.CommandText = @"
                DROP TABLE IF EXISTS brouillard CASCADE;
                DROP TABLE IF EXISTS brouillard_headers CASCADE;
                DROP TABLE IF EXISTS ecritures CASCADE;
                DROP TABLE IF EXISTS comptes CASCADE;
                DROP TABLE IF EXISTS tiers CASCADE;
                DROP TABLE IF EXISTS journaux CASCADE;
                DROP TABLE IF EXISTS user_societe_access CASCADE;
                DROP TABLE IF EXISTS societes CASCADE;
                DROP TABLE IF EXISTS utilisateurs CASCADE;
            ";
            await dropCmd.ExecuteNonQueryAsync();
            
            connection.Close();
            InitializeDatabase();
        }

        public async Task<List<EcritureDto>> GetEcritures(string societeCode, string journalCode)
        {
            var ecritures = new List<EcritureDto>();
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, JournalCode, Date, NumPiece, DatePiece, Compte, Tiers, Libelle, Debit, Credit FROM ecritures WHERE SocieteCode = @societeCode AND JournalCode = @journalCode ORDER BY Id";
            command.Parameters.AddWithValue("societeCode", societeCode);
            command.Parameters.AddWithValue("journalCode", journalCode);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                DateOnly? dateValue = null;
                if (!reader.IsDBNull(2))
                {
                    dateValue = DateOnly.FromDateTime(reader.GetDateTime(2));
                }
                ecritures.Add(new EcritureDto
                {
                    Id = reader.GetInt64(0),
                    JournalCode = reader.GetString(1),
                    Date = dateValue,
                    NumPiece = reader.IsDBNull(3) ? null : reader.GetString(3),
                    DatePiece = reader.IsDBNull(4) ? null : DateOnly.FromDateTime(reader.GetDateTime(4)),
                    Compte = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    Tiers = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    Libelle = reader.IsDBNull(7) ? "" : reader.GetString(7),
                    Debit = reader.IsDBNull(8) ? null : reader.GetDecimal(8),
                    Credit = reader.IsDBNull(9) ? null : reader.GetDecimal(9)
                });
            }
            return ecritures;
        }

        public async Task<long> SaveEcriture(string societeCode, EcritureDto ecriture)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            if (ecriture.Id == 0)
            {
                command.CommandText = @"INSERT INTO ecritures (SocieteCode, JournalCode, Date, NumPiece, DatePiece, Compte, Tiers, Libelle, Debit, Credit) VALUES (@societeCode, @journalCode, @date, @numPiece, @datePiece, @compte, @tiers, @libelle, @debit, @credit) RETURNING Id;";
                command.Parameters.AddWithValue("societeCode", societeCode);
            }
            else
            {
                command.CommandText = @"UPDATE ecritures SET JournalCode=@journalCode, Date=@date, NumPiece=@numPiece, DatePiece=@datePiece, Compte=@compte, Tiers=@tiers, Libelle=@libelle, Debit=@debit, Credit=@credit WHERE Id=@id RETURNING Id;";
                command.Parameters.AddWithValue("id", ecriture.Id);
            }
            
            command.Parameters.AddWithValue("journalCode", ecriture.JournalCode);
            command.Parameters.AddWithValue("date", ecriture.Date.HasValue ? (object)ecriture.Date.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value);
            command.Parameters.AddWithValue("numPiece", (object?)ecriture.NumPiece ?? DBNull.Value);
            command.Parameters.AddWithValue("datePiece", ecriture.DatePiece.HasValue ? (object)ecriture.DatePiece.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value);
            command.Parameters.AddWithValue("compte", ecriture.Compte ?? "");
            command.Parameters.AddWithValue("tiers", ecriture.Tiers ?? "");
            command.Parameters.AddWithValue("libelle", ecriture.Libelle ?? "");
            command.Parameters.AddWithValue("debit", ecriture.Debit.HasValue ? (object)ecriture.Debit.Value : DBNull.Value);
            command.Parameters.AddWithValue("credit", ecriture.Credit.HasValue ? (object)ecriture.Credit.Value : DBNull.Value);
            
            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task DeleteEcriture(long id)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM ecritures WHERE Id = @id";
            command.Parameters.AddWithValue("id", id);
            await command.ExecuteNonQueryAsync();
        }

        public async Task<List<JournalDto>> GetJournaux(string societeCode)
        {
            var journaux = new List<JournalDto>();
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Code, Libelle, Type, CompteBanque FROM journaux WHERE SocieteCode = @societeCode ORDER BY Code";
            command.Parameters.AddWithValue("societeCode", societeCode);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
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

        public async Task SaveJournal(string societeCode, JournalDto journal)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO journaux (Code, Libelle, Type, CompteBanque, SocieteCode) VALUES (@code, @libelle, @type, @compteBanque, @societeCode)
                                    ON CONFLICT (Code, SocieteCode) DO UPDATE SET Libelle = @libelle, Type = @type, CompteBanque = @compteBanque";
            command.Parameters.AddWithValue("societeCode", societeCode);
            command.Parameters.AddWithValue("code", journal.Code);
            command.Parameters.AddWithValue("libelle", journal.Libelle);
            command.Parameters.AddWithValue("type", journal.Type);
            command.Parameters.AddWithValue("compteBanque", journal.CompteBanque ?? "");
            await command.ExecuteNonQueryAsync();
        }

        public async Task DeleteJournal(string societeCode, string code)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM journaux WHERE SocieteCode = @societeCode AND Code = @code";
            command.Parameters.AddWithValue("societeCode", societeCode);
            command.Parameters.AddWithValue("code", code);
            await command.ExecuteNonQueryAsync();
        }

        public async Task<List<CompteDto>> GetComptes(string societeCode)
        {
            var comptes = new List<CompteDto>();
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Code, Intitule, Type FROM comptes WHERE SocieteCode = @societeCode ORDER BY Code";
            command.Parameters.AddWithValue("societeCode", societeCode);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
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

        public async Task SaveCompte(string societeCode, CompteDto compte)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO comptes (Code, Intitule, Type, SocieteCode) VALUES (@code, @intitule, @type, @societeCode)
                                    ON CONFLICT (Code, SocieteCode) DO UPDATE SET Intitule = @intitule, Type = @type";
            command.Parameters.AddWithValue("societeCode", societeCode);
            command.Parameters.AddWithValue("code", compte.Code);
            command.Parameters.AddWithValue("intitule", compte.Intitule);
            command.Parameters.AddWithValue("type", compte.Type);
            await command.ExecuteNonQueryAsync();
        }

        public async Task DeleteCompte(string societeCode, string code)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM comptes WHERE SocieteCode = @societeCode AND Code = @code";
            command.Parameters.AddWithValue("societeCode", societeCode);
            command.Parameters.AddWithValue("code", code);
            await command.ExecuteNonQueryAsync();
        }

        public async Task<List<TiersDto>> GetTiers(string societeCode)
        {
            var tiers = new List<TiersDto>();
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Code, Nom, Type FROM tiers WHERE SocieteCode = @societeCode ORDER BY Code";
            command.Parameters.AddWithValue("societeCode", societeCode);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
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

        public async Task SaveTiers(string societeCode, TiersDto t)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO tiers (SocieteCode, Code, Nom, Type) VALUES (@societeCode, @code, @nom, @type)
                                    ON CONFLICT (Code, SocieteCode) DO UPDATE SET Nom = @nom, Type = @type";
            command.Parameters.AddWithValue("societeCode", societeCode);
            command.Parameters.AddWithValue("code", t.Code);
            command.Parameters.AddWithValue("nom", t.Nom);
            command.Parameters.AddWithValue("type", t.Type);
            await command.ExecuteNonQueryAsync();
        }

        public async Task DeleteTiers(string societeCode, string code)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM tiers WHERE SocieteCode = @societeCode AND Code = @code";
            command.Parameters.AddWithValue("societeCode", societeCode);
            command.Parameters.AddWithValue("code", code);
            await command.ExecuteNonQueryAsync();
        }

        // ===== BROUILLARD HEADERS Methods =====

        public async Task<List<BrouillardHeaderDto>> GetBrouillardHeaders(string societeCode, string journalCode)
        {
            var headers = new List<BrouillardHeaderDto>();
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, JournalCode, Libelle, CreatedBy, CreatedAt, UpdatedAt FROM brouillard_headers WHERE SocieteCode = @societeCode AND JournalCode = @journalCode ORDER BY UpdatedAt DESC";
            command.Parameters.AddWithValue("societeCode", societeCode);
            command.Parameters.AddWithValue("journalCode", journalCode);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                headers.Add(new BrouillardHeaderDto
                {
                    Id = reader.GetInt64(0),
                    JournalCode = reader.GetString(1),
                    Libelle = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    CreatedBy = reader.IsDBNull(3) ? null : reader.GetString(3),
                    CreatedAt = reader.GetDateTime(4),
                    UpdatedAt = reader.GetDateTime(5)
                });
            }
            return headers;
        }

        public async Task<long> CreateBrouillardHeader(string societeCode, string journalCode, string libelle, string createdBy)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            var now = DateTime.Now;
            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO brouillard_headers (SocieteCode, JournalCode, Libelle, CreatedBy, CreatedAt, UpdatedAt) 
                                    VALUES (@societeCode, @journalCode, @libelle, @createdBy, @now, @now) RETURNING Id;";
            command.Parameters.AddWithValue("societeCode", societeCode);
            command.Parameters.AddWithValue("journalCode", journalCode);
            command.Parameters.AddWithValue("libelle", libelle);
            command.Parameters.AddWithValue("createdBy", createdBy);
            command.Parameters.AddWithValue("now", now);
            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task UpdateBrouillardHeader(long id, string libelle)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE brouillard_headers SET Libelle = @libelle, UpdatedAt = @now WHERE Id = @id";
            command.Parameters.AddWithValue("libelle", libelle);
            command.Parameters.AddWithValue("now", DateTime.Now);
            command.Parameters.AddWithValue("id", id);
            await command.ExecuteNonQueryAsync();
        }

        public async Task DeleteBrouillardHeader(long headerId)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            // Cascade delete handles lines, but explicit is fine too.
            using var delHeader = connection.CreateCommand();
            delHeader.CommandText = "DELETE FROM brouillard_headers WHERE Id = @headerId";
            delHeader.Parameters.AddWithValue("headerId", headerId);
            await delHeader.ExecuteNonQueryAsync();
        }

        // ===== BROUILLARD LINES Methods =====
        
        public async Task SaveBrouillard(long headerId, List<EcritureDto> ecritures)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            
            // Clear existing lines for this header
            using var clearCmd = connection.CreateCommand();
            clearCmd.CommandText = "DELETE FROM brouillard WHERE HeaderId = @headerId";
            clearCmd.Parameters.AddWithValue("headerId", headerId);
            await clearCmd.ExecuteNonQueryAsync();
            
            // Insert current entries
            using var transaction = await connection.BeginTransactionAsync();
            try
            {
                for (int i = 0; i < ecritures.Count; i++)
                {
                    var e = ecritures[i];
                    using var cmd = connection.CreateCommand();
                    cmd.Transaction = transaction;
                    cmd.CommandText = @"
                INSERT INTO brouillard (HeaderId, RowIndex, Date, NumPiece, DatePiece, Compte, Tiers, Libelle, Debit, Credit)
                VALUES (@headerId, @rowIndex, @Date, @NumPiece, @DatePiece, @Compte, @Tiers, @Libelle, @Debit, @Credit)";

                    cmd.Parameters.AddWithValue("headerId", headerId);
                    cmd.Parameters.AddWithValue("rowIndex", i);
            
                    cmd.Parameters.AddWithValue("Date", e.Date.HasValue ? (object)e.Date.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value);
                    cmd.Parameters.AddWithValue("NumPiece", (object?)e.NumPiece ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("DatePiece", e.DatePiece.HasValue ? (object)e.DatePiece.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value);
                    cmd.Parameters.AddWithValue("Compte", (object?)e.Compte ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("Tiers", (object?)e.Tiers ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("Libelle", (object?)e.Libelle ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("Debit", e.Debit ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("Credit", e.Credit ?? (object)DBNull.Value);
                    await cmd.ExecuteNonQueryAsync();
                }
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            // Update header timestamp
            using var updateHeader = connection.CreateCommand();
            updateHeader.CommandText = "UPDATE brouillard_headers SET UpdatedAt = @now WHERE Id = @headerId";
            updateHeader.Parameters.AddWithValue("now", DateTime.Now);
            updateHeader.Parameters.AddWithValue("headerId", headerId);
            await updateHeader.ExecuteNonQueryAsync();
        }

        public async Task<List<EcritureDto>> GetBrouillard(long headerId, string journalCode)
        {
            var ecritures = new List<EcritureDto>();
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
                command.CommandText = "SELECT Id, Date, NumPiece, DatePiece, Compte, Tiers, Libelle, Debit, Credit FROM brouillard WHERE HeaderId = @headerId ORDER BY RowIndex";
                command.Parameters.AddWithValue("headerId", headerId);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    ecritures.Add(new EcritureDto
                    {
                        Id = reader.GetInt64(0), // Assuming Id is now part of the brouillard table and EcritureDto
                        JournalCode = journalCode,
                        Date = reader.IsDBNull(1) ? null : DateOnly.FromDateTime(reader.GetDateTime(1)),
                        NumPiece = reader.IsDBNull(2) ? null : reader.GetString(2),
                        DatePiece = reader.IsDBNull(3) ? null : DateOnly.FromDateTime(reader.GetDateTime(3)),
                        Compte = reader.IsDBNull(4) ? "" : reader.GetString(4),
                        Tiers = reader.IsDBNull(5) ? null : reader.GetString(5),
                        Libelle = reader.IsDBNull(6) ? "" : reader.GetString(6),
                        Debit = reader.IsDBNull(7) ? null : reader.GetDecimal(7),
                        Credit = reader.IsDBNull(8) ? null : reader.GetDecimal(8)
                    });
                }
            return ecritures;
        }

        public async Task ClearBrouillard(long headerId)
        {
            await DeleteBrouillardHeader(headerId);
        }

        // ===== SEED COMPANY DATA =====

        public async Task SeedCompanyData(string societeCode)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            
            // Seed journaux
            using var cmdJournaux = connection.CreateCommand();
            cmdJournaux.CommandText = @"
                INSERT INTO journaux (SocieteCode, Code, Libelle, Type, CompteBanque) VALUES 
                (@sc, 'BQ', 'Journal de Banque', 'BQ', '512100'),
                (@sc, 'AC', 'Journal des Achats', 'AC', ''),
                (@sc, 'VT', 'Journal des Ventes', 'VT', ''),
                (@sc, 'OD', 'Opérations Diverses', 'OD', '')
                ON CONFLICT (Code, SocieteCode) DO NOTHING";
            cmdJournaux.Parameters.AddWithValue("sc", societeCode);
            await cmdJournaux.ExecuteNonQueryAsync();

            // Seed comptes (Full List)
            using var cmdComptes = connection.CreateCommand();
            cmdComptes.CommandText = @"
                INSERT INTO comptes (SocieteCode, Code, Intitule, Type) VALUES 
                (@sc, '101000', 'CAPITAL', 'G'),
                (@sc, '101100', 'CAPITAL SOUSCRIT-NON APPELÉ', 'G'),
                (@sc, '104200', 'PRIMES DE FUSION', 'G'),
                (@sc, '104300', 'PRIMES D''APPORT', 'G'),
                (@sc, '105100', 'RÉSERVE SPÉCIALE DE RÉÉVALUATION', 'G'),
                (@sc, '105200', 'ÉCART DE RÉÉVALUATION LIBRE', 'G'),
                (@sc, '105300', 'RÉSERVE DE RÉÉVALUATION', 'G'),
                (@sc, '105500', 'ÉCART DE RÉÉVALUATION AUTRES', 'G'),
                (@sc, '105700', 'AUTRES ÉCARTS DE RÉÉVALUATION FRANCE', 'G'),
                (@sc, '106000', 'RÉSERVES', 'G'),
                (@sc, '106100', 'RÉSERVE LÉGALE', 'G'),
                (@sc, '106110', 'RÉSERVE LÉGALE PROPREMENT DITE', 'G'),
                (@sc, '106120', 'PLUS VALUES NETTES LONG TERME', 'G'),
                (@sc, '106200', 'RÉSERVES INDISPONIBLES', 'G'),
                (@sc, '106300', 'RÉSERVES STATUTAIRES OU CONTRACTUELLES', 'G'),
                (@sc, '106400', 'RÉSERVES RÉGLEMENTÉES', 'G'),
                (@sc, '106480', 'AUTRES RÉSERVES RÉGLEMENTÉES', 'G'),
                (@sc, '106800', 'AUTRES RÉSERVES', 'G'),
                (@sc, '106810', 'RÉSERVE DE PROPRE ASSUREUR', 'G'),
                (@sc, '106880', 'RÉSERVES DIVERSES', 'G'),
                (@sc, '108000', 'COMPTE DE L''EXPLOITANT', 'G'),
                (@sc, '109000', 'ACTIONNAIRES : CAPITAL SOUSCRIT-NON APPELÉ', 'G'),
                (@sc, '110000', 'REPORT À NOUVEAU (SOLDE CRÉDITEUR)', 'G'),
                (@sc, '119000', 'REPORT À NOUVEAU (SOLDE DÉBITEUR)', 'G'),
                (@sc, '120000', 'RÉSULTAT DE L''EXERCICE (BÉNÉFICE)', 'G'),
                (@sc, '129000', 'RÉSULTAT DE L''EXERCICE (PERTE)', 'G'),
                (@sc, '130000', 'SUBVENTIONS D''INVESTISSEMENT', 'G'),
                (@sc, '131000', 'SUBVENTIONS D''ÉQUIPEMENT', 'G'),
                (@sc, '131100', 'SUBV. ÉQUIPEMENT ÉTAT', 'G'),
                (@sc, '131200', 'SUBV. ÉQUIPEMENT RÉGIONS', 'G'),
                (@sc, '131400', 'SUBV. ÉQUIPEMENT COMMUNE', 'G'),
                (@sc, '131500', 'SUBV. ÉQUIPEMENT COLLECT. PUBLIQUES', 'G'),
                (@sc, '131600', 'SUBV. ÉQUIPEMENT & ORGANISATIONS PRIVÉES', 'G'),
                (@sc, '131800', 'SUBV. ÉQUIPEMENT AUTRES', 'G'),
                (@sc, '138000', 'AUTRES SUBV. D''INVESTISSEMENT', 'G'),
                (@sc, '139110', 'SUBVENTIONS ÉQUIPEMENTS ÉTAT', 'G'),
                (@sc, '139120', 'SUBVENTIONS ÉQUIPEMENTS RÉGIONS', 'G'),
                (@sc, '139130', 'SUBVENTIONS ÉQUIPEMENT DÉPARTEMENTS', 'G'),
                (@sc, '139140', 'SUBVENTIONS ÉQUIPEMENTS COMMUNES', 'G'),
                (@sc, '139150', 'SUBVENTIONS ÉQUIP. COLLECTIVITÉS PUBLIQUES', 'G'),
                (@sc, '139160', 'SUBV. ÉQUIP. ENTREPRISES PUBLIQUES', 'G'),
                (@sc, '139170', 'SUBV. ÉQUIP. ENTITÉS & ORG. PRIVÉES', 'G'),
                (@sc, '139180', 'SUBV. ÉQUIPEMENT AUTRES', 'G'),
                (@sc, '139800', 'AUTRES SUBV. D''INVESTISSEMENT', 'G'),
                (@sc, '139810', 'SUBVENTIONS D''ÉQUIPEMENT', 'G'),
                (@sc, '142000', 'PROVISIONS RÉGLEMENTÉES RELATIVES AUX IMMO.', 'G'),
                (@sc, '142300', 'PROV. RÉG. RECONSTITUTION GISEMENTS MINES/PÉTROLE', 'G'),
                
                -- Ajouts essentiels usuels
                (@sc, '401000', 'FOURNISSEURS', 'G'),
                (@sc, '411000', 'CLIENTS', 'G'),
                (@sc, '512100', 'BANQUE', 'G'),
                (@sc, '530000', 'CAISSE', 'G'),
                (@sc, '607000', 'ACHATS MARCHANDISES', 'G'),
                (@sc, '707000', 'VENTES MARCHANDISES', 'G'),
                (@sc, '445660', 'TVA DEDUCTIBLE', 'G'),
                (@sc, '445710', 'TVA COLLECTEE', 'G')

                ON CONFLICT (Code, SocieteCode) DO NOTHING";
            cmdComptes.Parameters.AddWithValue("sc", societeCode);
            await cmdComptes.ExecuteNonQueryAsync();
        }

        // ===== SOCIETES Methods =====

        public async Task<List<SocieteDto>> GetSocietes()
        {
            var societes = new List<SocieteDto>();
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Code, Nom, Password, CreatedAt, CreatedBy FROM societes ORDER BY Nom";
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                societes.Add(new SocieteDto
                {
                    Code = reader.GetString(0),
                    Nom = reader.GetString(1),
                    Password = reader.IsDBNull(2) ? null : reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3),
                    CreatedBy = reader.IsDBNull(4) ? null : reader.GetString(4)
                });
            }
            return societes;
        }

        public async Task<SocieteDto?> GetSociete(string code)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Code, Nom, Password, CreatedAt, CreatedBy FROM societes WHERE Code = @code";
            command.Parameters.AddWithValue("code", code);
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new SocieteDto
                {
                    Code = reader.GetString(0),
                    Nom = reader.GetString(1),
                    Password = reader.IsDBNull(2) ? null : reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3),
                    CreatedBy = reader.IsDBNull(4) ? null : reader.GetString(4)
                };
            }
            return null;
        }

        public async Task<List<SocieteDto>> GetSocietesForUser(string username)
        {
            var societes = new List<SocieteDto>();
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT s.Code, s.Nom, s.Password, s.CreatedAt, s.CreatedBy 
                FROM societes s
                INNER JOIN user_societe_access usa ON s.Code = usa.SocieteCode
                WHERE usa.Username = @username
                ORDER BY s.Nom";
            command.Parameters.AddWithValue("username", username);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                societes.Add(new SocieteDto
                {
                    Code = reader.GetString(0),
                    Nom = reader.GetString(1),
                    Password = reader.IsDBNull(2) ? null : reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3),
                    CreatedBy = reader.IsDBNull(4) ? null : reader.GetString(4)
                });
            }
            return societes;
        }

        public async Task CreateSociete(SocieteDto societe)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO societes (Code, Nom, Password, CreatedAt, CreatedBy) 
                                    VALUES (@code, @nom, @password, @createdAt, @createdBy)";
            command.Parameters.AddWithValue("code", societe.Code);
            command.Parameters.AddWithValue("nom", societe.Nom);
            command.Parameters.AddWithValue("password", societe.Password ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("createdAt", societe.CreatedAt);
            command.Parameters.AddWithValue("createdBy", societe.CreatedBy ?? (object)DBNull.Value);
            await command.ExecuteNonQueryAsync();
        }

        public async Task DeleteSociete(string code)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM societes WHERE Code = @code";
            command.Parameters.AddWithValue("code", code);
            await command.ExecuteNonQueryAsync();
        }

        public async Task<bool> ValidateSocietePassword(string code, string? password)
        {
            var societe = await GetSociete(code);
            if (societe == null) return false;
            
            // Si pas de mot de passe défini, toujours valide
            if (string.IsNullOrEmpty(societe.Password)) return true;
            
            // Sinon, comparer
            return societe.Password == password;
        }

        // ===== UTILISATEURS Methods =====

        public async Task<UtilisateurDto?> GetUtilisateur(string username)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Username, CreatedAt FROM utilisateurs WHERE Username = @username";
            command.Parameters.AddWithValue("username", username);
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new UtilisateurDto
                {
                    Username = reader.GetString(0),
                    CreatedAt = reader.GetDateTime(1)
                };
            }
            return null;
        }

        public async Task CreateUtilisateur(string username)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO utilisateurs (Username, CreatedAt) VALUES (@username, @createdAt)";
            command.Parameters.AddWithValue("username", username);
            command.Parameters.AddWithValue("createdAt", DateTime.Now);
            await command.ExecuteNonQueryAsync();
        }

        public async Task<bool> UserHasAccessToSociete(string username, string societeCode)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM user_societe_access WHERE Username = @username AND SocieteCode = @societeCode";
            command.Parameters.AddWithValue("username", username);
            command.Parameters.AddWithValue("societeCode", societeCode);
            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result) > 0;
        }

        public async Task GrantUserAccessToSociete(string username, string societeCode)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO user_societe_access (Username, SocieteCode) VALUES (@username, @societeCode) ON CONFLICT DO NOTHING";
            command.Parameters.AddWithValue("username", username);
            command.Parameters.AddWithValue("societeCode", societeCode);
            await command.ExecuteNonQueryAsync();
        }

        public async Task<List<SocieteUserDto>> GetUsersForSociete(string societeCode)
        {
            var users = new List<SocieteUserDto>();
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT u.Username, u.CreatedAt 
                FROM utilisateurs u
                INNER JOIN user_societe_access usa ON u.Username = usa.Username
                WHERE usa.SocieteCode = @societeCode
                ORDER BY u.Username";
            command.Parameters.AddWithValue("societeCode", societeCode);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                users.Add(new SocieteUserDto
                {
                    Username = reader.GetString(0),
                    LinkedAt = reader.GetDateTime(1)
                });
            }
            return users;
        }

        public async Task UpdateSociete(SocieteDto societe)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE societes SET Nom = @nom, Password = @password WHERE Code = @code";
            command.Parameters.AddWithValue("code", societe.Code);
            command.Parameters.AddWithValue("nom", societe.Nom);
            command.Parameters.AddWithValue("password", societe.Password ?? (object)DBNull.Value);
            await command.ExecuteNonQueryAsync();
        }

        public async Task RevokeUserAccessToSociete(string username, string societeCode)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM user_societe_access WHERE Username = @username AND SocieteCode = @societeCode";
            command.Parameters.AddWithValue("username", username);
            command.Parameters.AddWithValue("societeCode", societeCode);
            await command.ExecuteNonQueryAsync();
        }

        // ===== DYNAMIC TEXTS (JSON) =====

        public async Task<Dictionary<string, string>> GetAllAppTexts(string societeCode)
        {
            var path = Path.Combine(_env.ContentRootPath, "Data", $"texts_{societeCode}.json");
            if (!File.Exists(path)) return new Dictionary<string, string>();
            
            try
            {
                var json = await File.ReadAllTextAsync(path);
                return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
            }
            catch
            {
                return new Dictionary<string, string>();
            }
        }

        public async Task SaveAppText(string societeCode, string key, string value)
        {
            var dataDir = Path.Combine(_env.ContentRootPath, "Data");
            if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);

            var path = Path.Combine(dataDir, $"texts_{societeCode}.json");
            Dictionary<string, string> texts;

            if (File.Exists(path))
            {
                try
                {
                    var json = await File.ReadAllTextAsync(path);
                    texts = JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
                }
                catch
                {
                    texts = new();
                }
            }
            else
            {
                texts = new();
            }

            texts[key] = value;

            var opts = new JsonSerializerOptions { WriteIndented = true };
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(texts, opts));
        }
    }
}
