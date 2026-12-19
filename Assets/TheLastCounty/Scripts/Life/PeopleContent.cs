namespace TheLastCounty
{
    /// <summary>
    /// Who lives in the county (Fase 3, M1: the smallest demonstration). The protected story cast is listed first,
    /// as data only (the chapter scripts keep placing and driving them, nothing here changes them). Then the
    /// residents with a routine: for now only Irene Haskell, the cook of the Lanchonete Encruzilhada.
    /// </summary>
    public static class PeopleContent
    {
        public static void Register()
        {
            People.Reset();
            // ---- protected story cast (names exactly as the chapter scripts create them)
            People.Protect("dorothy_hollis", CaseContent.Dorothy, "dorothy", true);
            People.Protect("malcolm_voss", "Malcolm Voss", "voss", false);
            People.Protect("dale_mercer", "Chefe Dale Mercer", "mercer", false);
            People.Protect("grace_okafor", "Grace Okafor", "okafor", true);
            People.Protect("luis_ortega", "Ajudante Luis Ortega", "ortega", false);
            People.Protect("thomas_reed", "Thomas Reed", "reed", false);
            People.Protect("ellen_reed", "Ellen Reed", "ellen", true);
            People.Protect("frank_doyle", "Frank Doyle", "doyle", false);
            People.Protect("rosa_delgado", "Rosa Delgado", "rosa", true);
            People.Protect("karl_brandt", "Karl Brandt", "brandt", false);
            People.Protect("sal_romano", "Sal Romano", "sal", false);
            People.Protect("gus_pell", "Gus Pell", "gus", false);
            People.Protect("henry_tan", "Henry Tan", "henry", false);
            People.Protect("peggy_lane", "Peggy Lane", "peggy", true);
            People.Protect("danny_tan", "Danny Tan", "danny", false);
            People.Protect("paul_whitlock", "Paul Whitlock", "paul", false);
            People.Protect("harlan_pike", "Juiz Harlan Pike", "pike", false);
            People.Protect("walt_kowalski", "Walt Kowalski", "ash_m1", false);
            People.Protect("mae_brennan", "Mae Brennan", "ash_f2", true);
            People.Protect("nina_vasquez", "Nina Vasquez", "ash_f0", true);
            People.MarkProtectedDone();

            // ---- residents with a routine (Vila da Encruzilhada, Vale do Cedro)
            People.Add(new PersonDef
            {
                id = "irene_haskell", displayName = "Irene Haskell", model = "vale_cook", female = true,
                role = "cozinheira da Lanchonete Encruzilhada",
                home = "casa_haskell", work = "lanchonete_encruzilhada", routine = "turno_lanchonete",
            });
        }
    }
}
