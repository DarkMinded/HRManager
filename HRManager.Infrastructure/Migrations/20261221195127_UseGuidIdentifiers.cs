using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRManager.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UseGuidIdentifiers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
            -- Drop foreign keys before changing referenced and referencing columns.
            ALTER TABLE "BaseSalaries" DROP CONSTRAINT "FK_BaseSalaries_Contracts_ContractId";
            ALTER TABLE "BaseSalaries" DROP CONSTRAINT "FK_BaseSalaries_Employees_EmployeeId";
            ALTER TABLE "Contacts" DROP CONSTRAINT "FK_Contacts_ContactType_ContactTypeId";
            ALTER TABLE "Contacts" DROP CONSTRAINT "FK_Contacts_Employees_EmployeeId";
            ALTER TABLE "Contracts" DROP CONSTRAINT "FK_Contracts_Employees_EmployeeId";
            ALTER TABLE "Departments" DROP CONSTRAINT "FK_Departments_Employees_HeadOfDepartmentId";
            ALTER TABLE "Document" DROP CONSTRAINT "FK_Document_HREvents_HREventId";
            ALTER TABLE "Employees" DROP CONSTRAINT "FK_Employees_Departments_DepartmentId";
            ALTER TABLE "Employees" DROP CONSTRAINT "FK_Employees_Positions_PositionId";
            ALTER TABLE "HREvents" DROP CONSTRAINT "FK_HREvents_Employees_EmployeeId";
            ALTER TABLE "HREvents" DROP CONSTRAINT "FK_HREvents_HREventTypes_EventTypeId";
            
            -- Drop identity and convert bigint identifiers to deterministic UUIDs.
            ALTER TABLE "Positions" ALTER COLUMN "Id" DROP IDENTITY IF EXISTS;
            ALTER TABLE "Positions" ALTER COLUMN "Id" TYPE uuid USING md5("Id"::text)::uuid;
            ALTER TABLE "HREventTypes" ALTER COLUMN "Id" DROP IDENTITY IF EXISTS;
            ALTER TABLE "HREventTypes" ALTER COLUMN "Id" TYPE uuid USING md5("Id"::text)::uuid;
            ALTER TABLE "HREvents" ALTER COLUMN "Id" DROP IDENTITY IF EXISTS;
            ALTER TABLE "HREvents" ALTER COLUMN "Id" TYPE uuid USING md5("Id"::text)::uuid;
            ALTER TABLE "HREvents" ALTER COLUMN "EventTypeId" TYPE uuid USING md5("EventTypeId"::text)::uuid;
            ALTER TABLE "HREvents" ALTER COLUMN "EmployeeId" TYPE uuid USING md5("EmployeeId"::text)::uuid;
            ALTER TABLE "Employees" ALTER COLUMN "Id" DROP IDENTITY IF EXISTS;
            ALTER TABLE "Employees" ALTER COLUMN "Id" TYPE uuid USING md5("Id"::text)::uuid;
            ALTER TABLE "Employees" ALTER COLUMN "PositionId" TYPE uuid USING CASE WHEN "PositionId" IS NULL THEN NULL ELSE md5("PositionId"::text)::uuid END;
            ALTER TABLE "Employees" ALTER COLUMN "DepartmentId" TYPE uuid USING CASE WHEN "DepartmentId" IS NULL THEN NULL ELSE md5("DepartmentId"::text)::uuid END;
            ALTER TABLE "Document" ALTER COLUMN "DocId" DROP IDENTITY IF EXISTS;
            ALTER TABLE "Document" ALTER COLUMN "DocId" TYPE uuid USING md5("DocId"::text)::uuid;
            ALTER TABLE "Document" ALTER COLUMN "HREventId" TYPE uuid USING CASE WHEN "HREventId" IS NULL THEN NULL ELSE md5("HREventId"::text)::uuid END;
            ALTER TABLE "Document" ALTER COLUMN "CreatedById" TYPE uuid USING md5("CreatedById"::text)::uuid;
            ALTER TABLE "Document" ALTER COLUMN "LastModifiedById" TYPE uuid USING md5("LastModifiedById"::text)::uuid;
            ALTER TABLE "Departments" ALTER COLUMN "Id" DROP IDENTITY IF EXISTS;
            ALTER TABLE "Departments" ALTER COLUMN "Id" TYPE uuid USING md5("Id"::text)::uuid;
            ALTER TABLE "Departments" ALTER COLUMN "HeadOfDepartmentId" TYPE uuid USING CASE WHEN "HeadOfDepartmentId" IS NULL THEN NULL ELSE md5("HeadOfDepartmentId"::text)::uuid END;
            ALTER TABLE "Contracts" ALTER COLUMN "Id" DROP IDENTITY IF EXISTS;
            ALTER TABLE "Contracts" ALTER COLUMN "Id" TYPE uuid USING md5("Id"::text)::uuid;
            ALTER TABLE "Contracts" ALTER COLUMN "EmployeeId" TYPE uuid USING md5("EmployeeId"::text)::uuid;
            ALTER TABLE "ContactType" ALTER COLUMN "Id" DROP IDENTITY IF EXISTS;
            ALTER TABLE "ContactType" ALTER COLUMN "Id" TYPE uuid USING md5("Id"::text)::uuid;
            ALTER TABLE "Contacts" ALTER COLUMN "EmployeeId" TYPE uuid USING CASE WHEN "EmployeeId" IS NULL THEN NULL ELSE md5("EmployeeId"::text)::uuid END;
            ALTER TABLE "Contacts" ALTER COLUMN "ContactTypeId" DROP DEFAULT;
            ALTER TABLE "Contacts" ALTER COLUMN "ContactTypeId" TYPE uuid USING md5("ContactTypeId"::text)::uuid;
            ALTER TABLE "BaseSalaries" ALTER COLUMN "Id" DROP IDENTITY IF EXISTS;
            ALTER TABLE "BaseSalaries" ALTER COLUMN "Id" TYPE uuid USING md5("Id"::text)::uuid;
            ALTER TABLE "BaseSalaries" ALTER COLUMN "EmployeeId" TYPE uuid USING md5("EmployeeId"::text)::uuid;
            ALTER TABLE "BaseSalaries" ALTER COLUMN "ContractId" DROP DEFAULT;
            ALTER TABLE "BaseSalaries" ALTER COLUMN "ContractId" TYPE uuid USING md5("ContractId"::text)::uuid;
            
            -- Recreate foreign keys with the original delete behaviors.
            ALTER TABLE "BaseSalaries" ADD CONSTRAINT "FK_BaseSalaries_Contracts_ContractId" FOREIGN KEY ("ContractId") REFERENCES "Contracts" ("Id") ON DELETE CASCADE;
            ALTER TABLE "BaseSalaries" ADD CONSTRAINT "FK_BaseSalaries_Employees_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "Employees" ("Id") ON DELETE CASCADE;
            ALTER TABLE "Contacts" ADD CONSTRAINT "FK_Contacts_ContactType_ContactTypeId" FOREIGN KEY ("ContactTypeId") REFERENCES "ContactType" ("Id") ON DELETE CASCADE;
            ALTER TABLE "Contacts" ADD CONSTRAINT "FK_Contacts_Employees_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "Employees" ("Id") ON DELETE CASCADE;
            ALTER TABLE "Contracts" ADD CONSTRAINT "FK_Contracts_Employees_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "Employees" ("Id") ON DELETE CASCADE;
            ALTER TABLE "Departments" ADD CONSTRAINT "FK_Departments_Employees_HeadOfDepartmentId" FOREIGN KEY ("HeadOfDepartmentId") REFERENCES "Employees" ("Id") ON DELETE SET NULL;
            ALTER TABLE "Document" ADD CONSTRAINT "FK_Document_HREvents_HREventId" FOREIGN KEY ("HREventId") REFERENCES "HREvents" ("Id") ON DELETE NO ACTION;
            ALTER TABLE "Employees" ADD CONSTRAINT "FK_Employees_Departments_DepartmentId" FOREIGN KEY ("DepartmentId") REFERENCES "Departments" ("Id") ON DELETE SET NULL;
            ALTER TABLE "Employees" ADD CONSTRAINT "FK_Employees_Positions_PositionId" FOREIGN KEY ("PositionId") REFERENCES "Positions" ("Id") ON DELETE SET NULL;
            ALTER TABLE "HREvents" ADD CONSTRAINT "FK_HREvents_Employees_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "Employees" ("Id") ON DELETE CASCADE;
            ALTER TABLE "HREvents" ADD CONSTRAINT "FK_HREvents_HREventTypes_EventTypeId" FOREIGN KEY ("EventTypeId") REFERENCES "HREventTypes" ("Id") ON DELETE RESTRICT;
            """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
            -- Drop foreign keys before changing referenced and referencing columns.
            ALTER TABLE "BaseSalaries" DROP CONSTRAINT "FK_BaseSalaries_Contracts_ContractId";
            ALTER TABLE "BaseSalaries" DROP CONSTRAINT "FK_BaseSalaries_Employees_EmployeeId";
            ALTER TABLE "Contacts" DROP CONSTRAINT "FK_Contacts_ContactType_ContactTypeId";
            ALTER TABLE "Contacts" DROP CONSTRAINT "FK_Contacts_Employees_EmployeeId";
            ALTER TABLE "Contracts" DROP CONSTRAINT "FK_Contracts_Employees_EmployeeId";
            ALTER TABLE "Departments" DROP CONSTRAINT "FK_Departments_Employees_HeadOfDepartmentId";
            ALTER TABLE "Document" DROP CONSTRAINT "FK_Document_HREvents_HREventId";
            ALTER TABLE "Employees" DROP CONSTRAINT "FK_Employees_Departments_DepartmentId";
            ALTER TABLE "Employees" DROP CONSTRAINT "FK_Employees_Positions_PositionId";
            ALTER TABLE "HREvents" DROP CONSTRAINT "FK_HREvents_Employees_EmployeeId";
            ALTER TABLE "HREvents" DROP CONSTRAINT "FK_HREvents_HREventTypes_EventTypeId";
            
            -- Convert UUID identifiers back to bigint values.
            ALTER TABLE "Positions" ALTER COLUMN "Id" TYPE bigint USING ('x' || substr(replace("Id"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "HREventTypes" ALTER COLUMN "Id" TYPE bigint USING ('x' || substr(replace("Id"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "HREvents" ALTER COLUMN "Id" TYPE bigint USING ('x' || substr(replace("Id"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "HREvents" ALTER COLUMN "EventTypeId" TYPE bigint USING ('x' || substr(replace("EventTypeId"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "HREvents" ALTER COLUMN "EmployeeId" TYPE bigint USING ('x' || substr(replace("EmployeeId"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "Employees" ALTER COLUMN "Id" TYPE bigint USING ('x' || substr(replace("Id"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "Employees" ALTER COLUMN "PositionId" TYPE bigint USING CASE WHEN "PositionId" IS NULL THEN NULL ELSE ('x' || substr(replace("PositionId"::text, '-', ''), 1, 7))::bit(28)::bigint END;
            ALTER TABLE "Employees" ALTER COLUMN "DepartmentId" TYPE bigint USING CASE WHEN "DepartmentId" IS NULL THEN NULL ELSE ('x' || substr(replace("DepartmentId"::text, '-', ''), 1, 7))::bit(28)::bigint END;
            ALTER TABLE "Document" ALTER COLUMN "DocId" TYPE bigint USING ('x' || substr(replace("DocId"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "Document" ALTER COLUMN "HREventId" TYPE bigint USING CASE WHEN "HREventId" IS NULL THEN NULL ELSE ('x' || substr(replace("HREventId"::text, '-', ''), 1, 7))::bit(28)::bigint END;
            ALTER TABLE "Document" ALTER COLUMN "CreatedById" TYPE bigint USING ('x' || substr(replace("CreatedById"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "Document" ALTER COLUMN "LastModifiedById" TYPE bigint USING ('x' || substr(replace("LastModifiedById"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "Departments" ALTER COLUMN "Id" TYPE bigint USING ('x' || substr(replace("Id"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "Departments" ALTER COLUMN "HeadOfDepartmentId" TYPE bigint USING CASE WHEN "HeadOfDepartmentId" IS NULL THEN NULL ELSE ('x' || substr(replace("HeadOfDepartmentId"::text, '-', ''), 1, 7))::bit(28)::bigint END;
            ALTER TABLE "Contracts" ALTER COLUMN "Id" TYPE bigint USING ('x' || substr(replace("Id"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "Contracts" ALTER COLUMN "EmployeeId" TYPE bigint USING ('x' || substr(replace("EmployeeId"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "ContactType" ALTER COLUMN "Id" TYPE bigint USING ('x' || substr(replace("Id"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "Contacts" ALTER COLUMN "EmployeeId" TYPE bigint USING CASE WHEN "EmployeeId" IS NULL THEN NULL ELSE ('x' || substr(replace("EmployeeId"::text, '-', ''), 1, 7))::bit(28)::bigint END;
            ALTER TABLE "Contacts" ALTER COLUMN "ContactTypeId" TYPE bigint USING ('x' || substr(replace("ContactTypeId"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "BaseSalaries" ALTER COLUMN "Id" TYPE bigint USING ('x' || substr(replace("Id"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "BaseSalaries" ALTER COLUMN "EmployeeId" TYPE bigint USING ('x' || substr(replace("EmployeeId"::text, '-', ''), 1, 7))::bit(28)::bigint;
            ALTER TABLE "BaseSalaries" ALTER COLUMN "ContractId" TYPE bigint USING ('x' || substr(replace("ContractId"::text, '-', ''), 1, 7))::bit(28)::bigint;
            
            -- Restore identity columns and advance their sequences past existing rows.
            ALTER TABLE "Positions" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY;
            ALTER TABLE "HREventTypes" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY;
            ALTER TABLE "HREvents" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY;
            ALTER TABLE "Employees" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY;
            ALTER TABLE "Document" ALTER COLUMN "DocId" ADD GENERATED BY DEFAULT AS IDENTITY;
            ALTER TABLE "Departments" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY;
            ALTER TABLE "Contracts" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY;
            ALTER TABLE "ContactType" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY;
            ALTER TABLE "BaseSalaries" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY;
            SELECT setval(pg_get_serial_sequence('"Positions"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Positions"), 0) + 1, false);
            SELECT setval(pg_get_serial_sequence('"HREventTypes"', 'Id'), COALESCE((SELECT MAX("Id") FROM "HREventTypes"), 0) + 1, false);
            SELECT setval(pg_get_serial_sequence('"HREvents"', 'Id'), COALESCE((SELECT MAX("Id") FROM "HREvents"), 0) + 1, false);
            SELECT setval(pg_get_serial_sequence('"Employees"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Employees"), 0) + 1, false);
            SELECT setval(pg_get_serial_sequence('"Document"', 'DocId'), COALESCE((SELECT MAX("DocId") FROM "Document"), 0) + 1, false);
            SELECT setval(pg_get_serial_sequence('"Departments"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Departments"), 0) + 1, false);
            SELECT setval(pg_get_serial_sequence('"Contracts"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Contracts"), 0) + 1, false);
            SELECT setval(pg_get_serial_sequence('"ContactType"', 'Id'), COALESCE((SELECT MAX("Id") FROM "ContactType"), 0) + 1, false);
            SELECT setval(pg_get_serial_sequence('"BaseSalaries"', 'Id'), COALESCE((SELECT MAX("Id") FROM "BaseSalaries"), 0) + 1, false);
            
            -- Recreate foreign keys with the original delete behaviors.
            ALTER TABLE "BaseSalaries" ADD CONSTRAINT "FK_BaseSalaries_Contracts_ContractId" FOREIGN KEY ("ContractId") REFERENCES "Contracts" ("Id") ON DELETE CASCADE;
            ALTER TABLE "BaseSalaries" ADD CONSTRAINT "FK_BaseSalaries_Employees_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "Employees" ("Id") ON DELETE CASCADE;
            ALTER TABLE "Contacts" ADD CONSTRAINT "FK_Contacts_ContactType_ContactTypeId" FOREIGN KEY ("ContactTypeId") REFERENCES "ContactType" ("Id") ON DELETE CASCADE;
            ALTER TABLE "Contacts" ADD CONSTRAINT "FK_Contacts_Employees_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "Employees" ("Id") ON DELETE CASCADE;
            ALTER TABLE "Contracts" ADD CONSTRAINT "FK_Contracts_Employees_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "Employees" ("Id") ON DELETE CASCADE;
            ALTER TABLE "Departments" ADD CONSTRAINT "FK_Departments_Employees_HeadOfDepartmentId" FOREIGN KEY ("HeadOfDepartmentId") REFERENCES "Employees" ("Id") ON DELETE SET NULL;
            ALTER TABLE "Document" ADD CONSTRAINT "FK_Document_HREvents_HREventId" FOREIGN KEY ("HREventId") REFERENCES "HREvents" ("Id") ON DELETE NO ACTION;
            ALTER TABLE "Employees" ADD CONSTRAINT "FK_Employees_Departments_DepartmentId" FOREIGN KEY ("DepartmentId") REFERENCES "Departments" ("Id") ON DELETE SET NULL;
            ALTER TABLE "Employees" ADD CONSTRAINT "FK_Employees_Positions_PositionId" FOREIGN KEY ("PositionId") REFERENCES "Positions" ("Id") ON DELETE SET NULL;
            ALTER TABLE "HREvents" ADD CONSTRAINT "FK_HREvents_Employees_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "Employees" ("Id") ON DELETE CASCADE;
            ALTER TABLE "HREvents" ADD CONSTRAINT "FK_HREvents_HREventTypes_EventTypeId" FOREIGN KEY ("EventTypeId") REFERENCES "HREventTypes" ("Id") ON DELETE RESTRICT;
            """);
        }
    }
}
