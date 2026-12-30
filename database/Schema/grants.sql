REVOKE EXECUTE ON ALL ROUTINES IN SCHEMA pas FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Profile_f", pas."Access_f", pas."UserRoles_u", pas."Role_u" TO pas_api;
