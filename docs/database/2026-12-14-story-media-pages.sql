-- Private illustrated page media for the published story catalogue. The API checks entitlements before returning non-preview pages.
CREATE TABLE catalogue."StoryMediaPages" (
  "StoryId" uuid NOT NULL REFERENCES catalogue."Stories" ("Id") ON DELETE CASCADE,
  "PageNumber" integer NOT NULL CHECK ("PageNumber" BETWEEN 1 AND 20),
  "MimeType" character varying(32) NOT NULL DEFAULT 'image/jpeg',
  "ImageBytes" bytea NOT NULL,
  "CreatedAt" timestamp with time zone NOT NULL DEFAULT now(),
  CONSTRAINT "PK_StoryMediaPages" PRIMARY KEY ("StoryId", "PageNumber")
);
ALTER TABLE catalogue."StoryMediaPages" ENABLE ROW LEVEL SECURITY;
REVOKE ALL ON TABLE catalogue."StoryMediaPages" FROM anon, authenticated;
