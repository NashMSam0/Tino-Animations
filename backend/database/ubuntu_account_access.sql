-- Apply on Supabase after creating the tino_book_api runtime role.
GRANT USAGE ON SCHEMA identity, billing TO tino_book_api;
GRANT SELECT, INSERT, UPDATE ON identity."AspNetUsers" TO tino_book_api;
GRANT SELECT ON identity."AspNetRoles", identity."AspNetUserRoles", identity."AspNetRoleClaims", identity."AspNetUserClaims" TO tino_book_api;
GRANT SELECT, DELETE ON identity."AspNetUserTokens" TO tino_book_api;

CREATE POLICY tino_api_user_read ON identity."AspNetUsers" FOR SELECT TO tino_book_api USING (true);
CREATE POLICY tino_api_user_register ON identity."AspNetUsers" FOR INSERT TO tino_book_api WITH CHECK (true);
CREATE POLICY tino_api_user_update ON identity."AspNetUsers" FOR UPDATE TO tino_book_api USING (true) WITH CHECK (true);
CREATE POLICY tino_api_role_read ON identity."AspNetRoles" FOR SELECT TO tino_book_api USING (true);
CREATE POLICY tino_api_user_role_read ON identity."AspNetUserRoles" FOR SELECT TO tino_book_api USING (true);
CREATE POLICY tino_api_role_claim_read ON identity."AspNetRoleClaims" FOR SELECT TO tino_book_api USING (true);
CREATE POLICY tino_api_user_claim_read ON identity."AspNetUserClaims" FOR SELECT TO tino_book_api USING (true);
CREATE POLICY tino_api_setup_read ON identity."AspNetUserTokens" FOR SELECT TO tino_book_api
    USING ("LoginProvider" = 'UbuntuStories' AND "Name" = 'InitialPassword');
CREATE POLICY tino_api_setup_consume ON identity."AspNetUserTokens" FOR DELETE TO tino_book_api
    USING ("LoginProvider" = 'UbuntuStories' AND "Name" = 'InitialPassword');

GRANT SELECT ON billing."Customers", billing."Purchases", billing."Subscriptions", billing."SubscriptionPlans" TO tino_book_api;
CREATE POLICY tino_api_customers_read ON billing."Customers" FOR SELECT TO tino_book_api USING (true);
CREATE POLICY tino_api_purchases_read ON billing."Purchases" FOR SELECT TO tino_book_api USING (true);
CREATE POLICY tino_api_subscriptions_read ON billing."Subscriptions" FOR SELECT TO tino_book_api USING (true);
CREATE POLICY tino_api_plans_read ON billing."SubscriptionPlans" FOR SELECT TO tino_book_api USING (true);

CREATE POLICY tino_api_administrator_media ON catalogue."StoryMediaPages" FOR SELECT TO tino_book_api
USING (
    EXISTS (
        SELECT 1
        FROM identity."AspNetUserRoles" AS membership
        JOIN identity."AspNetRoles" AS role ON role."Id" = membership."RoleId"
        WHERE membership."UserId" = NULLIF(current_setting('tino.media_user_id', true), '')
          AND role."NormalizedName" = 'ADMINISTRATOR'
    )
    AND EXISTS (
        SELECT 1 FROM catalogue."Stories" AS story
        WHERE story."Id" = "StoryMediaPages"."StoryId" AND story."IsPublished"
    )
);
