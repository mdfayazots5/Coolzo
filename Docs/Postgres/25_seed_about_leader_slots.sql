-- About page leader photos (CZ-208): image slots about.leader1 to about.leader4, filled from the
-- admin CMS "Images" tab. Names and roles are content blocks about.leader.N. Idempotent. PostgreSQL.

INSERT INTO public."tblScreenImageSlot"
    ("PageKey", "SlotKey", "Breakpoint", "RecommendedWidth", "RecommendedHeight", "AltText", "SuggestedAIPrompt", "ImageUrl", "IsActive", "CreatedBy", "DateCreated", "IPAddress", "IsDeleted")
SELECT 'about', 'leader' || n, 'desktop', 800, 1000, 'Coolzo leadership photo ' || n, '', '', TRUE, 'System', NOW(), '127.0.0.1', FALSE
FROM generate_series(1, 4) AS n
WHERE NOT EXISTS (
    SELECT 1 FROM public."tblScreenImageSlot" t
    WHERE t."PageKey" = 'about' AND t."SlotKey" = 'leader' || n AND t."Breakpoint" = 'desktop' AND t."IsDeleted" = FALSE
);
