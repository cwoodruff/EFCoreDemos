-- The Christmas Eve experiment from the blog post, by hand, in T-SQL.
-- EF Core 10 doesn't create vector indexes or call VECTOR_SEARCH; EF Core 11 does.
-- This script lets you see what the engine does today without upgrading anything.
--
-- Run "dotnet run --project src/NorthPole.Workshop -- scale 50000" first.
-- Run this with QUOTED_IDENTIFIER ON (VS Code's MSSQL extension and Rider both default to ON;
-- with sqlcmd, pass -I).
--
-- Vector indexes are a preview feature in SQL Server 2025. Two things to know before you start:
--   1. Building the index is slow. 50,000 rows took about five minutes in a 2-vCPU container.
--   2. While the index exists, the table rejects INSERT, UPDATE and DELETE (Msg 42231).
--      That is why this script only touches WarehouseItems, and why it drops the index at the end.

USE NorthPole;
GO

ALTER DATABASE SCOPED CONFIGURATION SET PREVIEW_FEATURES = ON;
GO

CREATE VECTOR INDEX IX_WarehouseItems_Embedding
    ON dbo.WarehouseItems (Embedding)
    WITH (METRIC = 'cosine', TYPE = 'diskann');
GO

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
GO

DECLARE @timmy vector(384) =
(
    SELECT l.Embedding
    FROM dbo.Letters AS l
    INNER JOIN dbo.Children AS c ON c.Id = l.ChildId
    WHERE c.Name = N'Timmy Novak'
);

-- Approximate: walks the index.
SELECT t.Sku, s.distance
FROM VECTOR_SEARCH(
         TABLE = dbo.WarehouseItems AS t,
         COLUMN = Embedding,
         SIMILAR_TO = @timmy,
         METRIC = 'cosine',
         TOP_N = 5) AS s
ORDER BY s.distance;

-- Exact: what EF Core 10's VectorDistance sends. Reads every row.
SELECT TOP (5) Sku, VECTOR_DISTANCE('cosine', Embedding, @timmy) AS distance
FROM dbo.WarehouseItems
ORDER BY distance;
GO

-- Prove the table is read-only while the index exists. This fails with Msg 42231.
INSERT INTO dbo.WarehouseItems (Sku, Embedding)
SELECT TOP (1) N'NP-TEST', Embedding FROM dbo.WarehouseItems;
GO

-- Put everything back.
DROP INDEX IX_WarehouseItems_Embedding ON dbo.WarehouseItems;
GO

ALTER DATABASE SCOPED CONFIGURATION SET PREVIEW_FEATURES = OFF;
GO
