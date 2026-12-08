using System.Collections.Generic;

namespace CrimsonCampus
{
    public static partial class CrimsonLoc
    {
        // Traductions supplementaires pour Deutsch (idx 0), Italiano (idx 1), Portugues (idx 2)
        // utilisees automatiquement par CrimsonLoc.Pick(fr, en, es).
        private static readonly Dictionary<string, string[]> ExtraPickTr = new Dictionary<string, string[]>
        {
            // Ecran titre (Landing)
            { "CONTINUER", new[] { "FORTSETZEN", "CONTINUA", "CONTINUAR" } },
            { "NOUVELLE PARTIE", new[] { "NEUES SPIEL", "NUOVA PARTITA", "NOVO JOGO" } },
            { "ARMOIRE", new[] { "GARDEROBE", "GUARDAROBA", "GUARDA-ROUPA" } },
            { "OPTIONS", new[] { "OPTIONEN", "OPZIONI", "OPCOES" } },
            { "QUITTER", new[] { "BEENDEN", "ESCI", "SAIR" } },
            { "PARTIE SAUVEGARDEE", new[] { "SPIEL GESPEICHERT", "PARTITA SALVATA", "JOGO SALVO" } },
            { "PARTIE EN COURS", new[] { "LAUFENDES SPIEL", "PARTITA IN CORSO", "PARTIDA EM ANDAMENTO" } },
            { "Partie reprise !", new[] { "Spiel fortgesetzt!", "Partita ripresa!", "Partida retomada!" } },
            { "Nouvelle partie ?", new[] { "Neues Spiel?", "Nuova partita?", "Novo jogo?" } },
            { "Tout effacer (Sang, Meute, Ameliorations, Roses et Missions) pour repartir a zero ?", new[] { "Alle gespeicherten Fortschritte loschen und neu beginnen?", "Cancellare tutti i progressi salvati e ricominciare da zero?", "Apagar todo o progresso salvo e comecar do zero?" } },

            // Menu Pause & Options
            { "COMMANDES & AIDE", new[] { "STEUERUNG & HILFE", "COMANDI E AIUTO", "CONTROLES E AJUDA" } },
            { "GUIDE RAPIDE", new[] { "KURZANLEITUNG", "GUIDA RAPIDA", "GUIA RAPIDO" } },
            { "SAUVEGARDER LA PARTIE", new[] { "SPIEL SPEICHERN", "SALVA PARTITA", "SALVAR JOGO" } },
            { "PARTIE SAUVEGARDEE !", new[] { "SPIEL GESPEICHERT!", "PARTITA SALVATA!", "JOGO SALVO!" } },
            { "Partie sauvegardee ! Tu peux quitter sans rien perdre.", new[] { "Gespeichert! Du kannst sicher beenden.", "Salvato! Puoi uscire senza perdere nulla.", "Salvo! Voce pode sair sem perder nada." } },
            { "Sauvegarde a jour", new[] { "Speicherstand aktuell", "Salvataggio aggiornato", "Salvamento atualizado" } },
            { "CARTES (MODE TEST)", new[] { "KARTEN (TESTMODUS)", "MAPPE (MODALITA TEST)", "MAPAS (MODO TESTE)" } },
            { "RECOMMENCER LA RUN", new[] { "LAUF NEUSTARTEN", "RICOMINCIA RUN", "REINICIAR PARTIDA" } },
            { "SAUVEGARDER & MENU", new[] { "SPEICHERN & MENU", "SALVA E MENU", "SALVAR E MENU" } },
            { "SAUVEGARDER & QUITTER", new[] { "SPEICHERN & BEENDEN", "SALVA ED ESCI", "SALVAR E SAIR" } },
            { "REVOIR L'HISTOIRE", new[] { "STORY ANSEHEN", "RIVEDI STORIA", "REVER HISTORIA" } },
            { "REVOIR LA VICTOIRE", new[] { "SIEG ANSEHEN", "RIVEDI VITTORIA", "REVER VITORIA" } },
            { "Recommencer la run ?", new[] { "Lauf neu starten?", "Ricominciare la run?", "Reiniciar partida?" } },
            { "Recommencer cette run a zero ? Tes Roses Eternelles et tes Reliques sont conservees.", new[] { "Diesen Lauf neu starten? Deine Ewigen Rosen und Relikte bleiben erhalten.", "Ricominciare questa partita da zero? Rose Eterne e Reliquie restano salvate.", "Reiniciar esta partida do zero? Suas Rosas Eternas e Reliquias sao mantidas." } },
            { "Nouvelle partie commencee !", new[] { "Neuer Lauf gestartet!", "Nuova partita iniziata!", "Nova partida iniciada!" } },
            { "Sauvegarder et quitter la partie ?", new[] { "Speichern und zum Titelmenu?", "Salvare e tornare al menu?", "Salvar e voltar ao menu?" } },
            { "Ta partie en cours sera sauvegardee. Tu pourras la reprendre plus tard avec CONTINUER.", new[] { "Dein Lauf wird gespeichert. Wahle spater FORTSETZEN zum Weiterspielen.", "La tua partita sara salvata. Potrai riprenderla con CONTINUA.", "Sua partida sera salva. Voce pode retoma-la depois em CONTINUAR." } },
            { "Sauvegarder et quitter le jeu ?", new[] { "Speichern und Spiel beenden?", "Salvare e uscire dal gioco?", "Salvar e sair do jogo?" } },
            { "Ta partie en cours sera sauvegardee. Tu la retrouveras en cliquant sur CONTINUER.", new[] { "Dein Lauf wird gespeichert. Klicke beim nachsten Mal auf FORTSETZEN.", "La tua partita sara salvata. Clicca CONTINUA per riprenderla.", "Sua partida sera salva. Clique em CONTINUAR da proxima vez." } },
            { "AUDIO & JEU", new[] { "AUDIO & SPIEL", "AUDIO E GIOCO", "AUDIO E JOGO" } },
            { "AFFICHAGE", new[] { "ANZEIGE", "SCHERMO", "TELA" } },
            { "Volume global", new[] { "Gesamtlautstarke", "Volume generale", "Volume geral" } },
            { "Volume SFX", new[] { "SFX-Lautstarke", "Volume SFX", "Volume SFX" } },
            { "Volume musique", new[] { "Musiklautstarke", "Volume musica", "Volume musica" } },
            { "Echelle UI", new[] { "UI-Skalierung", "Scala UI", "Escala UI" } },
            { "Limite FPS", new[] { "FPS-Limit", "Limite FPS", "Limite FPS" } },
            { "Test : Rose & Varehim", new[] { "Test: Rose & Varehim", "Test: Rosa & Varehim", "Teste: Rosa e Varehim" } },
            { "Clavier & Manette — Appuie sur une touche ou survole une commande pour l'animer", new[] { "Tastatur & Controller — Taste drucken oder Steuerung bewegen", "Tastiera e Controller — Premi un tasto o passa su un comando", "Teclado e Controle — Pressione uma tecla ou passe o mouse" } },

            // HUD, Boutons d'action, Grimoire & Combat
            { "VERR.", new[] { "GESP.", "BLOCC.", "BLOQ." } },
            { "SACRIFICE... +50%", new[] { "OPFER... +50%", "SACRIFICIO... +50%", "SACRIFICIO... +50%" } },
            { "NOUVELLE RUN", new[] { "NEUER LAUF", "NUOVA PARTITA", "NOVA PARTIDA" } },
            { "GRAPHE AMELIORATIONS", new[] { "UPGRADE-RADAR", "RADAR POTENZIAMENTI", "RADAR MELHORIAS" } },
            { "APERCU : ", new[] { "VORSCHAU: ", "ANTEPRIMA: ", "PREVIA: " } },
            { "Taille Aura", new[] { "Aura-Grosse", "Dim. Aura", "Tam. Aura" } },
            { "Puiss. Aura", new[] { "Aura-Kraft", "Pot. Aura", "Pod. Aura" } },
            { "Sang x", new[] { "Blut x", "Sangue x", "Sangue x" } },
            { "Apparition", new[] { "Spawn-Rate", "Comparsa", "Aparicao" } },
            { "Attraction", new[] { "Anziehung", "Attrazione", "Atracao" } },
            { "Actuel", new[] { "Aktuell", "Attuale", "Atual" } },
            { "+Gain", new[] { "+Bonus", "+Guadagno", "+Ganho" } },
            { "Survol=+Gain", new[] { "Hover=+Bonus", "Passa=+Guad.", "Hover=+Ganho" } },
            { "Vit.", new[] { "Tmp.", "Vel.", "Vel." } },
            { "Puiss.", new[] { "Krft.", "Pot.", "Pod." } },
            { "App.", new[] { "Spwn", "Comp", "Apar" } },
            { "Attr.", new[] { "Anz.", "Attr.", "Atr." } },
            { "Descends de l'arbre pour ouvrir le Grimoire !", new[] { "Klettere vom Baum herunter, um das Grimoire zu offnen!", "Scendi dall'albero per aprire il Grimorio!", "Desca da arvore para abrir o Grimorio!" } },
            { "LUNE DE SANG !", new[] { "BLUTMOND!", "LUNA DI SANGUE!", "LUA DE SANGUE!" } },
            { "VICTOIRE !", new[] { "SIEG!", "VITTORIA!", "VITORIA!" } },
            { "PASSER", new[] { "UBERSPRINGEN", "SALTA", "PULAR" } },
            { "SUIVANT", new[] { "WEITER", "AVANTI", "PROXIMO" } },
            { "FERMER", new[] { "SCHLIESSEN", "CHIUDI", "FECHAR" } },
            { "ACTIVER", new[] { "AKTIVIEREN", "ATTIVA", "ATIVAR" } },
            { "DESACTIVER", new[] { "DEAKTIVIEREN", "DISATTIVA", "DESATIVAR" } },
            { "DEBLOQUE", new[] { "FREIGESCHALTET", "SBLOCCATO", "DESBLOQUEADO" } },
            { "VERROUILLE", new[] { "GESPERRT", "BLOCCATO", "BLOQUEADO" } },
            { "MAX", new[] { "MAX", "MAX", "MAX" } },
            { "GRATUIT", new[] { "KOSTENLOS", "GRATIS", "GRATIS" } },
            { "PRET", new[] { "BEREIT", "PRONTO", "PRONTO" } },
            { "Son coupe [O]", new[] { "Ton stumm [O]", "Audio disattivato [O]", "Som silenciado [O]" } },
            { "Son active [O]", new[] { "Ton an [O]", "Audio attivato [O]", "Som ativado [O]" } },
            { "Clavier : [B / TAB] Grimoire  |  [ECHAP / P] Pause  |  [O] Son  |  [M] Cartes", new[] { "Tastatur: [B / TAB] Grimoire  |  [ESC / P] Pause  |  [O] Ton  |  [M] Karten", "Tastiera: [B / TAB] Grimorio  |  [ESC / P] Pausa  |  [O] Audio  |  [M] Mappe", "Teclado: [B / TAB] Grimorio  |  [ESC / P] Pausa  |  [O] Som  |  [M] Mapas" } },
            { "La cour classique avant le duel final contre Morgana. Prix : Couronne & Cape Royale.", new[] { "Der klassische Hof vor Morganas Endduell. Preis: Konigskrone & Umhang.", "Il cortile classico prima del duello finale contro Morgana. Premio: Corona & Mantello Reale.", "O patio classico antes do duelo final contra Morgana. Premio: Coroa e Capa Real." } },
        };

        private static bool TryTranslateExtra(string fr, string en, int langIndex, out string translated)
        {
            translated = null;
            int slot = langIndex - 3; // 0 = DE, 1 = IT, 2 = PT
            if (slot < 0 || slot > 2) return false;

            if (!string.IsNullOrEmpty(fr) && ExtraPickTr.TryGetValue(fr, out string[] arr) && arr != null && slot < arr.Length)
            {
                translated = arr[slot];
                return true;
            }
            return false;
        }
    }
}
