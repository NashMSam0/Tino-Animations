-- Server-side runtime policies for the single provisioned site owner.
CREATE TABLE identity."ProvisionedSiteAdmin" (
    "UserId" text PRIMARY KEY REFERENCES identity."AspNetUsers" ("Id") ON DELETE CASCADE,
    "Singleton" boolean NOT NULL UNIQUE DEFAULT true CHECK ("Singleton")
);
ALTER TABLE identity."ProvisionedSiteAdmin" ENABLE ROW LEVEL SECURITY;
REVOKE ALL ON identity."ProvisionedSiteAdmin" FROM PUBLIC, anon, authenticated, tino_book_api;

CREATE FUNCTION identity.is_provisioned_site_admin(candidate text)
RETURNS boolean
LANGUAGE sql STABLE SECURITY DEFINER SET search_path = pg_catalog
AS $$
    SELECT EXISTS (
        SELECT 1
        FROM identity."ProvisionedSiteAdmin" AS owner
        JOIN identity."AspNetUserRoles" AS membership ON membership."UserId" = owner."UserId"
        JOIN identity."AspNetRoles" AS role ON role."Id" = membership."RoleId"
        WHERE owner."UserId" = candidate AND role."NormalizedName" = 'ADMINISTRATOR'
    )
$$;
REVOKE ALL ON FUNCTION identity.is_provisioned_site_admin(text) FROM PUBLIC, anon, authenticated;
GRANT EXECUTE ON FUNCTION identity.is_provisioned_site_admin(text) TO tino_book_api;

GRANT USAGE ON SCHEMA identity TO tino_book_api;
GRANT SELECT, UPDATE ON identity."AspNetUsers" TO tino_book_api;
GRANT SELECT ON identity."AspNetRoles", identity."AspNetUserRoles", identity."AspNetRoleClaims", identity."AspNetUserClaims" TO tino_book_api;
GRANT SELECT, DELETE ON identity."AspNetUserTokens" TO tino_book_api;

CREATE POLICY tino_api_owner_read ON identity."AspNetUsers" FOR SELECT TO tino_book_api
    USING (identity.is_provisioned_site_admin("Id"));
CREATE POLICY tino_api_owner_update ON identity."AspNetUsers" FOR UPDATE TO tino_book_api
    USING (identity.is_provisioned_site_admin("Id")) WITH CHECK (identity.is_provisioned_site_admin("Id"));
CREATE POLICY tino_api_administrator_role_read ON identity."AspNetRoles" FOR SELECT TO tino_book_api
    USING ("NormalizedName" = 'ADMINISTRATOR');
CREATE POLICY tino_api_owner_role_read ON identity."AspNetUserRoles" FOR SELECT TO tino_book_api
    USING (identity.is_provisioned_site_admin("UserId"));
CREATE POLICY tino_api_administrator_role_claim_read ON identity."AspNetRoleClaims" FOR SELECT TO tino_book_api
    USING (EXISTS (SELECT 1 FROM identity."AspNetRoles" AS role WHERE role."Id" = "AspNetRoleClaims"."RoleId" AND role."NormalizedName" = 'ADMINISTRATOR'));
CREATE POLICY tino_api_owner_claim_read ON identity."AspNetUserClaims" FOR SELECT TO tino_book_api
    USING (identity.is_provisioned_site_admin("UserId"));
CREATE POLICY tino_api_owner_setup_read ON identity."AspNetUserTokens" FOR SELECT TO tino_book_api
    USING (identity.is_provisioned_site_admin("UserId") AND "LoginProvider" = 'UbuntuStories' AND "Name" = 'InitialPassword');
CREATE POLICY tino_api_owner_setup_consume ON identity."AspNetUserTokens" FOR DELETE TO tino_book_api
    USING (identity.is_provisioned_site_admin("UserId") AND "LoginProvider" = 'UbuntuStories' AND "Name" = 'InitialPassword');

CREATE POLICY tino_api_administrator_media ON catalogue."StoryMediaPages" FOR SELECT TO tino_book_api
USING (
    identity.is_provisioned_site_admin(NULLIF(current_setting('tino.media_user_id', true), ''))
    AND EXISTS (
        SELECT 1 FROM catalogue."Stories" AS story
        WHERE story."Id" = "StoryMediaPages"."StoryId" AND story."IsPublished"
    )
);
