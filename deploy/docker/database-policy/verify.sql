-- Check effective privileges, including PUBLIC and column-level grants.
-- This file can also run independently after a restore or a policy change.
DO $checks$
DECLARE
    rel text;
BEGIN
    IF current_database() <> 'ghaylinsight-db'
       OR has_database_privilege('insight_app',current_database(),'CREATE,TEMPORARY')
       OR EXISTS (SELECT FROM pg_namespace WHERE nspname !~ '^pg_'
          AND has_schema_privilege('insight_app',oid,'CREATE'))
       OR EXISTS (SELECT FROM pg_roles r WHERE rolname IN ('insight_app','insight_migrator')
          AND (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls OR NOT rolcanlogin
            OR EXISTS (SELECT FROM pg_auth_members WHERE member=r.oid OR roleid=r.oid)
            OR EXISTS (SELECT FROM pg_db_role_setting WHERE setrole=r.oid)))
       OR EXISTS (SELECT FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
          WHERE n.nspname !~ '^pg_' AND n.nspname <> 'information_schema'
            AND c.relkind IN ('r','p','v','m','f') AND (
                c.relowner='insight_app'::regrole
                OR has_table_privilege('insight_app',c.oid,'TRUNCATE,REFERENCES,TRIGGER,MAINTAIN')
                OR has_any_column_privilege('insight_app',c.oid,'REFERENCES')))
       OR NOT has_table_privilege('insight_app','hangfire.job','INSERT')
       OR NOT has_table_privilege('insight_app','tenant."Tenants"','INSERT')
       OR NOT has_table_privilege('insight_app','audit."AuditRecords"','DELETE')
       OR has_any_column_privilege('insight_app','audit."AuditRecords"','UPDATE')
    THEN
        RAISE EXCEPTION 'Unexpected database role policy. Review ownership, memberships and grants.';
    END IF;
    FOREACH rel IN ARRAY ARRAY['public."__EFMigrationsHistory"','hangfire.schema'] LOOP
        IF NOT has_table_privilege('insight_app',rel,'SELECT')
           OR has_any_column_privilege('insight_app',rel,'INSERT,UPDATE')
           OR has_table_privilege('insight_app',rel,'DELETE') THEN
            RAISE EXCEPTION 'Unexpected database role policy for migration metadata %',rel;
        END IF;
    END LOOP;
    FOREACH rel IN ARRAY ARRAY[
        'insight."Records"'
    ] LOOP
        IF NOT has_table_privilege('insight_app',rel,'SELECT')
           OR NOT has_table_privilege('insight_app',rel,'INSERT')
           OR NOT has_table_privilege('insight_app',rel,'UPDATE')
           OR has_table_privilege('insight_app',rel,'DELETE') THEN
            RAISE EXCEPTION 'Unexpected database role policy for product data %',rel;
        END IF;
    END LOOP;
    FOREACH rel IN ARRAY ARRAY[
        'insight."ReportEvents"',
        'workflows."Decisions"',
        'organizations."History"',
        'billing."WalletTransactions"',
        'tickets."SlaHistory"'
    ] LOOP
        IF NOT has_table_privilege('insight_app',rel,'SELECT')
           OR NOT has_table_privilege('insight_app',rel,'INSERT')
           OR has_any_column_privilege('insight_app',rel,'UPDATE')
           OR has_table_privilege('insight_app',rel,'DELETE') THEN
            RAISE EXCEPTION 'Unexpected database role policy for append-only rows %',rel;
        END IF;
    END LOOP;
END
$checks$;
