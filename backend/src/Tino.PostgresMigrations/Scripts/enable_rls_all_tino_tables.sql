-- Supabase API roles receive no row access until explicit policies are added.
-- The ASP.NET Core backend connects directly using its database connection.
ALTER TABLE public."__EFMigrationsHistory" ENABLE ROW LEVEL SECURITY;
ALTER TABLE identity."AspNetRoles" ENABLE ROW LEVEL SECURITY;
ALTER TABLE identity."AspNetUsers" ENABLE ROW LEVEL SECURITY;
ALTER TABLE identity."AspNetRoleClaims" ENABLE ROW LEVEL SECURITY;
ALTER TABLE identity."AspNetUserClaims" ENABLE ROW LEVEL SECURITY;
ALTER TABLE identity."AspNetUserLogins" ENABLE ROW LEVEL SECURITY;
ALTER TABLE identity."AspNetUserRoles" ENABLE ROW LEVEL SECURITY;
ALTER TABLE identity."AspNetUserTokens" ENABLE ROW LEVEL SECURITY;
ALTER TABLE billing."Customers" ENABLE ROW LEVEL SECURITY;
ALTER TABLE billing."SubscriptionPlans" ENABLE ROW LEVEL SECURITY;
ALTER TABLE billing."Payments" ENABLE ROW LEVEL SECURITY;
ALTER TABLE billing."Purchases" ENABLE ROW LEVEL SECURITY;
ALTER TABLE billing."Subscriptions" ENABLE ROW LEVEL SECURITY;
ALTER TABLE catalogue."Stories" ENABLE ROW LEVEL SECURITY;
