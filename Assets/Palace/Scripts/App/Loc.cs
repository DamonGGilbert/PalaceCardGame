using System;
using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // Translations: English (the text written in the code), Polish and Spanish.
    public static class Loc
    {
        public const int English = 0, Polish = 1, Spanish = 2;

        private static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>();
        private static readonly List<(string prefix, string suffix, string key)> patterns = new List<(string, string, string)>();

        // 0 English, 1 Polish, 2 Spanish (Settings > Language).
        public static int Current
        {
            get
            {
                if (!Application.isPlaying) return English;   // editor tools always build in English
                if (TestLanguage >= 0) return TestLanguage;
                if (cached < 0) cached = GameSettings.Language;
                return cached;
            }
        }

        private static int cached = -1;

        // TESTING ONLY (command line -palace-lang N): show a language without saving it.
        public static int TestLanguage = -1;

        // Call after the language setting changes.
        public static void Refresh() => cached = -1;

        // First launch: match the phone's language when we have it.
        public static int DeviceDefault()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Polish: return Polish;
                case SystemLanguage.Spanish: return Spanish;
                default: return English;
            }
        }

        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english)) return english;
            int lang = Current;
            if (lang == English) return english;
            if (table.TryGetValue(english, out var t)) return Pick(t, lang, english);

            // Messages with a value in the middle, e.g. "Needs J or higher" matches "Needs {0} or higher".
            foreach (var p in patterns)
            {
                if (english.Length <= p.prefix.Length + p.suffix.Length) continue;
                if (!english.StartsWith(p.prefix, StringComparison.Ordinal) || !english.EndsWith(p.suffix, StringComparison.Ordinal)) continue;
                string middle = english.Substring(p.prefix.Length, english.Length - p.prefix.Length - p.suffix.Length);
                return string.Format(Pick(table[p.key], lang, p.key), T(middle));
            }
            return english;
        }

        public static string F(string englishFormat, params object[] args)
        {
            try { return string.Format(T(englishFormat), args); }
            catch (FormatException) { return string.Format(englishFormat, args); }
        }

        // 1st / 2nd / 3rd in English, "1." in Polish, "1.º" in Spanish.
        public static string Ordinal(int n)
        {
            switch (Current)
            {
                case Polish: return n + ".";
                case Spanish: return n + ".º";
                default:
                    int mod100 = n % 100;
                    string suffix = mod100 >= 11 && mod100 <= 13 ? "th" : (n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th");
                    return n + suffix;
            }
        }

        private static string Pick(string[] t, int lang, string english)
        {
            string s = lang - 1 < t.Length ? t[lang - 1] : null;
            return string.IsNullOrEmpty(s) ? english : s;
        }

        private static void Add(string en, string pl, string es)
        {
            table[en] = new[] { pl, es };
            int at = en.IndexOf("{0}", StringComparison.Ordinal);
            if (at >= 0 && en.IndexOf("{1}", StringComparison.Ordinal) < 0)
                patterns.Add((en.Substring(0, at), en.Substring(at + 3), en));
        }

        // The table: English, Polish, Spanish

        static Loc()
        {
            // main menu
            Add("THE CLASSIC CARD GAME", "KLASYCZNA GRA KARCIANA", "EL CLÁSICO JUEGO DE CARTAS");
            Add("Single Player", "Jeden gracz", "Un jugador");
            Add("Multiplayer", "Gra wieloosobowa", "Multijugador");
            Add("Customise", "Personalizuj", "Personalizar");
            Add("How to Play", "Jak grać", "Cómo jugar");
            Add("Settings", "Ustawienia", "Ajustes");
            Add("Credits", "Twórcy", "Créditos");
            Add("Exit", "Wyjdź", "Salir");
            Add("Back", "Wstecz", "Atrás");
            Add("{0} coins", "Monety: {0}", "{0} monedas");

            // single player
            Add("Your name", "Twoje imię", "Tu nombre");
            Add("Enter your name", "Wpisz swoje imię", "Escribe tu nombre");
            Add("Please choose a different name.", "Wybierz inną nazwę.", "Elige otro nombre.");
            Add("That purchase couldn't be verified, so nothing was added.", "Nie udało się potwierdzić zakupu, więc nic nie dodano.", "No se pudo verificar la compra, así que no se añadió nada.");
            Add("Computer opponents: {0}", "Przeciwnicy komputerowi: {0}", "Rivales del ordenador: {0}");
            Add("{0} players at the table, 1 deck", "Graczy przy stole: {0}, 1 talia", "{0} jugadores en la mesa, 1 baraja");
            Add("{0} players at the table, {1} decks", "Graczy przy stole: {0}, talie: {1}", "{0} jugadores en la mesa, {1} barajas");
            Add("Start Game", "Zacznij grę", "Empezar");

            // settings
            Add("Sound & speed", "Dźwięk i tempo", "Sonido y velocidad");
            Add("Display", "Wygląd", "Pantalla");
            Add("Cloud save", "Zapis w chmurze", "Guardado en la nube");
            Add("Save & ads", "Zapis i reklamy", "Guardado y anuncios");
            Add("Personalised ads", "Spersonalizowane reklamy", "Anuncios personalizados");
            Add("Ads in Shedhead", "Reklamy w Shedhead", "Anuncios en Shedhead");
            Add("Yes, personalise", "Tak, personalizuj", "Sí, personalizar");
            Add("Yes please", "Tak, poproszę", "Sí, por favor");
            Add("Shedhead is free and has a few ads. Would you like to see ads that match your interests? You'll see the same number of ads either way. You can change this any time in Settings, under Personalised ads.",
                "Shedhead jest darmowy i ma kilka reklam. Czy chcesz widzieć reklamy dopasowane do twoich zainteresowań? Reklam będzie tyle samo w obu przypadkach. Możesz to zmienić w każdej chwili w Ustawieniach, w opcji Spersonalizowane reklamy.",
                "Shedhead es gratis y tiene algunos anuncios. ¿Quieres ver anuncios relacionados con tus intereses? Verás el mismo número de anuncios en cualquier caso. Puedes cambiarlo cuando quieras en Ajustes, en Anuncios personalizados.");
            Add("Sound effects", "Efekty dźwiękowe", "Efectos de sonido");
            Add("Vibration", "Wibracje", "Vibración");
            Add("Animations", "Animacje", "Animaciones");
            Add("Computer speed", "Tempo komputera", "Velocidad del ordenador");
            Add("Frame rate", "Klatki na sekundę", "Fotogramas");
            Add("Language", "Język", "Idioma");
            Add("Text size", "Rozmiar tekstu", "Tamaño del texto");
            Add("Card colours", "Kolory kart", "Colores de cartas");
            Add("Hand order", "Kolejność kart", "Orden de la mano");
            Add("Off", "Wył.", "No");
            Add("On", "Wł.", "Sí");
            Add("Fast", "Szybko", "Rápido");
            Add("Normal", "Normalnie", "Normal");
            Add("Relaxed", "Spokojnie", "Tranquilo");
            Add("Quick", "Szybko", "Rápido");
            Add("Large", "Duży", "Grande");
            Add("2 colours", "2 kolory", "2 colores");
            Add("4 colours", "4 kolory", "4 colores");
            Add("By rank", "Wg wartości", "Por valor");
            Add("By suit", "Wg koloru", "Por palo");
            Add("Changes are saved automatically.", "Zmiany zapisują się automatycznie.", "Los cambios se guardan solos.");
            Add("Table, cards and card backs are on the Customise screen.", "Stół, karty i rewersy zmienisz w Personalizacji.", "La mesa, las cartas y los reversos están en Personalizar.");
            Add("4 colours: diamonds are blue and clubs are green, so every suit stands out.",
                "4 kolory: karo jest niebieskie, a trefl zielony, więc każdy kolor łatwo odróżnić.",
                "4 colores: los diamantes son azules y los tréboles verdes, para distinguir cada palo.");
            Add("Back up your coins, unlocks and purchases.", "Zachowaj kopię monet, odblokowań i zakupów.",
                "Guarda una copia de tus monedas, desbloqueos y compras.");
            Add("Back up your coins, unlocks and purchases. Sign in with Google Play Games (Android) or Game Center (iPhone) to take them to another phone.",
                "Zachowaj kopię monet, odblokowań i zakupów. Zaloguj się przez Google Play Games (Android) lub Game Center (iPhone), aby przenieść je na inny telefon.",
                "Guarda una copia de tus monedas, desbloqueos y compras. Inicia sesión con Google Play Games (Android) o Game Center (iPhone) para llevarlas a otro móvil.");
            Add("Sign in with {0}", "Zaloguj przez {0}", "Iniciar sesión con {0}");
            Add("Sync now", "Synchronizuj", "Sincronizar");
            Add("Signed in with {0}.", "Zalogowano przez {0}.", "Sesión iniciada con {0}.");
            Add("Signing in...", "Logowanie...", "Iniciando sesión...");
            Add("Sign-in was cancelled.", "Logowanie anulowane.", "Inicio de sesión cancelado.");
            Add("Signing in works on Android and iPhone.", "Logowanie działa na Androidzie i iPhonie.", "El inicio de sesión funciona en Android y iPhone.");
            Add("Finish your online game first.", "Najpierw dokończ grę online.", "Termina primero tu partida en línea.");
            Add("On this device, progress is backed up, but only this device can restore it.",
                "Na tym urządzeniu postęp jest zapisany, ale przywróci go tylko to urządzenie.",
                "En este dispositivo tu progreso tiene copia, pero solo este dispositivo puede recuperarlo.");
            Add("Not signed in: progress is backed up, but only this device can restore it.",
                "Nie zalogowano: postęp jest zapisany, ale przywróci go tylko to urządzenie.",
                "Sin sesión: tu progreso tiene copia, pero solo este dispositivo puede recuperarlo.");
            Add("Cloud save isn't included in this version yet.", "Zapis w chmurze nie jest jeszcze dostępny w tej wersji.", "El guardado en la nube aún no está en esta versión.");
            Add("Syncing...", "Synchronizacja...", "Sincronizando...");
            Add("Opening sign-in...", "Otwieranie logowania...", "Abriendo el inicio de sesión...");
            Add("Progress saved to your account.", "Postęp zapisany na Twoim koncie.", "Progreso guardado en tu cuenta.");
            Add("Progress backed up on this device's cloud save.", "Postęp zapisany w chmurze tego urządzenia.", "Progreso guardado en la nube de este dispositivo.");
            Add("Cloud save isn't set up yet (the game needs linking to Unity Cloud).", "Zapis w chmurze nie jest jeszcze skonfigurowany (gra wymaga połączenia z Unity Cloud).", "El guardado en la nube aún no está configurado (el juego debe vincularse a Unity Cloud).");
            Add("No internet connection - progress is still saved on this device.", "Brak internetu - postęp jest nadal zapisany na tym urządzeniu.", "Sin conexión - el progreso sigue guardado en este dispositivo.");
            Add("Couldn't sync right now - progress is still saved on this device.", "Nie udało się zsynchronizować - postęp jest nadal zapisany na tym urządzeniu.", "No se pudo sincronizar - el progreso sigue guardado en este dispositivo.");
            Add("Install the Cloud Save package to enable this (see Docs/Cloud-Save-Setup.md).", "Zainstaluj pakiet Cloud Save, aby to włączyć (zob. Docs/Cloud-Save-Setup.md).", "Instala el paquete Cloud Save para activarlo (ver Docs/Cloud-Save-Setup.md).");

            // credits
            Add("Game design, house rules and programming", "Projekt gry, zasady domowe i programowanie", "Diseño del juego, reglas de la casa y programación");
            Add("Additional programming, art and sound", "Dodatkowe programowanie, grafika i dźwięk", "Programación adicional, arte y sonido");
            Add("Built with Claude (Anthropic)", "Zbudowane z Claude (Anthropic)", "Creado con Claude (Anthropic)");
            Add("Made with Unity", "Stworzone w Unity", "Hecho con Unity");
            Add("Fonts: Alegreya and Liberation Sans (SIL Open Font License)", "Czcionki: Alegreya i Liberation Sans (SIL Open Font License)", "Fuentes: Alegreya y Liberation Sans (SIL Open Font License)");
            Add("All card art, table art and sounds are generated in code for this game.", "Cała grafika kart i stołów oraz dźwięki są generowane w kodzie tej gry.", "Todo el arte de cartas y mesas y los sonidos se generan por código para este juego.");
            Add("Translations: English, Polski, Español", "Tłumaczenia: English, Polski, Español", "Traducciones: English, Polski, Español");

            // customise + shop
            Add("Table", "Stół", "Mesa");
            Add("Cards", "Karty", "Cartas");
            Add("Card back", "Rewers", "Reverso");
            Add("Banner", "Baner", "Cartel");
            Add("Name style", "Styl imienia", "Estilo de nombre");
            Add("Effects", "Efekty", "Efectos");
            Add("Shop", "Sklep", "Tienda");
            Add("Equip", "Załóż", "Equipar");
            Add("Equipped", "Założone", "Equipado");
            Add("Owned", "Posiadane", "Comprado");
            Add("Claim", "Odbierz", "Reclamar");
            Add("Watch an ad", "Obejrzyj reklamę", "Ver un anuncio");
            Add("Buy  {0}", "Kup  {0}", "Comprar  {0}");
            Add("Bonus Coins", "Monety bonusowe", "Monedas extra");
            Add("+{0} coins", "+{0} monet", "+{0} monedas");
            Add("+{0} coins!", "+{0} monet!", "¡+{0} monedas!");
            Add("{0} left today", "Dziś zostało: {0}", "Quedan {0} hoy");
            Add("Supporter Pack (Shop)", "Pakiet Wspierającego (Sklep)", "Pack Mecenas (Tienda)");
            Add("Restore purchases", "Przywróć zakupy", "Restaurar compras");
            Add("Win games to earn coins: 1st place pays 50, and every finish earns something.",
                "Wygrywaj, aby zdobywać monety: 1. miejsce daje 50, a każde ukończenie coś przynosi.",
                "Gana partidas para conseguir monedas: el 1.º puesto da 50 y cada final da algo.");
            Add("{0} equipped.", "Założono: {0}.", "{0} equipado.");
            Add("You need {0} more coins for {1}.", "Brakuje Ci {0} monet na: {1}.", "Te faltan {0} monedas para {1}.");
            Add("Unlocked {0}!", "Odblokowano: {0}!", "¡Desbloqueado: {0}!");
            Add("No bonus available right now.", "Bonus jest teraz niedostępny.", "No hay bonificación ahora mismo.");
            Add("You already own {0}.", "Masz już: {0}.", "Ya tienes {0}.");
            Add("Thank you! {0} has been added.", "Dziękujemy! Dodano: {0}.", "¡Gracias! Se ha añadido {0}.");
            Add("Small Bag of Coins", "Mały worek monet", "Bolsa pequeña de monedas");
            Add("Medium Bag of Coins", "Średni worek monet", "Bolsa mediana de monedas");
            Add("Big Bag of Coins", "Duży worek monet", "Bolsa grande de monedas");
            Add("2,500 coins", "2500 monet", "2.500 monedas");
            Add("10,000 coins: most popular", "10 000 monet: najpopularniejsze", "10.000 monedas: la más popular");
            Add("30,000 coins: best value", "30 000 monet: najlepsza oferta", "30.000 monedas: la mejor oferta");
            Add("Royal Gold", "Królewskie złoto", "Oro real");
            Add("Royal", "Królewski", "Real");
            Add("card", "karta", "carta");
            Add("cards", "karty", "cartas");
            Add("FOUR OF A KIND!", "KARETA!", "¡PÓKER!");
            Add("Remove Ads", "Usuń reklamy", "Quitar anuncios");
            Add("No ads after matches, and bonus coins without watching an ad", "Bez reklam po meczach i bonusowe monety bez oglądania reklam", "Sin anuncios después de las partidas y monedas extra sin ver anuncios");
            Add("Connecting to the store...", "Łączenie ze sklepem...", "Conectando con la tienda...");
            Add("The store is unavailable right now.", "Sklep jest teraz niedostępny.", "La tienda no está disponible ahora.");
            Add("Couldn't load the shop.", "Nie udało się wczytać sklepu.", "No se pudo cargar la tienda.");
            Add("The shop isn't available in this version.", "Sklep nie jest dostępny w tej wersji.", "La tienda no está disponible en esta versión.");
            Add("Test store: purchases are free (editor / development builds only).", "Sklep testowy: zakupy są darmowe (tylko wersje deweloperskie).", "Tienda de prueba: las compras son gratis (solo versiones de desarrollo).");
            Add("Test store: nothing to restore.", "Sklep testowy: nic do przywrócenia.", "Tienda de prueba: nada que restaurar.");
            Add("Purchase didn't go through ({0}).", "Zakup się nie powiódł ({0}).", "La compra no se completó ({0}).");
            Add("Your purchase is waiting for approval.", "Zakup czeka na zatwierdzenie.", "Tu compra está pendiente de aprobación.");
            Add("That item isn't available right now.", "Ten przedmiot jest teraz niedostępny.", "Ese artículo no está disponible ahora.");
            Add("Purchases restored.", "Przywrócono zakupy.", "Compras restauradas.");
            Add("Couldn't restore purchases: {0}", "Nie udało się przywrócić zakupów: {0}", "No se pudieron restaurar las compras: {0}");

            // cosmetic names
            Add("Pub Green", "Zieleń pubu", "Verde de pub");
            Add("Casino Green", "Zieleń kasyna", "Verde casino");
            Add("Crimson Velvet", "Karmazynowy aksamit", "Terciopelo carmesí");
            Add("Midnight Blue", "Granat północy", "Azul medianoche");
            Add("Casino Blue", "Błękit kasyna", "Azul casino");
            Add("Casino Red", "Czerwień kasyna", "Rojo casino");
            Add("Lagoon (animated)", "Laguna (animowana)", "Laguna (animada)");
            Add("Parlour", "Salonik", "Salita");
            Add("Casino", "Kasyno", "Casino");
            Add("Midnight Gold", "Złota Północ", "Oro Medianoche");
            Add("Oxblood Rosette", "Bordowa rozeta", "Roseta granate");
            Add("Casino Burgundy", "Burgund kasyna", "Burdeos casino");
            Add("Casino Navy", "Granat kasyna", "Marino casino");
            Add("Emerald Rosette", "Szmaragdowa rozeta", "Roseta esmeralda");
            Add("Midnight Rosette", "Rozeta północy", "Roseta medianoche");
            Add("Walnut", "Orzech", "Nogal");
            Add("Slate", "Łupek", "Pizarra");
            Add("Stitched Leather", "Szyta skóra", "Cuero cosido");
            Add("Polished Brass", "Polerowany mosiądz", "Latón pulido");
            Add("Supporter Gold", "Złoto Wspierającego", "Oro de Mecenas");
            Add("Plain", "Zwykły", "Sencillo");
            Add("Gilded", "Złocony", "Dorado");
            Add("Frost", "Szron", "Escarcha");
            Add("Neon", "Neon", "Neón");
            Add("Blaze", "Płomień", "Llamarada");
            Add("Royal (Supporter)", "Królewski (Wspierający)", "Real (Mecenas)");
            Add("Fire & Embers", "Ogień i żar", "Fuego y brasas");
            Add("Water", "Woda", "Agua");
            Add("England", "Anglia", "Inglaterra");
            Add("Scotland", "Szkocja", "Escocia");
            Add("United Kingdom", "Wielka Brytania", "Reino Unido");
            Add("Ireland", "Irlandia", "Irlanda");
            Add("Poland", "Polska", "Polonia");
            Add("Spain", "Hiszpania", "España");
            Add("France", "Francja", "Francia");
            Add("Germany", "Niemcy", "Alemania");
            Add("Italy", "Włochy", "Italia");
            Add("USA", "USA", "EE. UU.");
            Add("Netherlands", "Holandia", "Países Bajos");
            Add("Belgium", "Belgia", "Bélgica");
            Add("Luxembourg", "Luksemburg", "Luxemburgo");
            Add("Austria", "Austria", "Austria");
            Add("Switzerland", "Szwajcaria", "Suiza");
            Add("Sweden", "Szwecja", "Suecia");
            Add("Norway", "Norwegia", "Noruega");
            Add("Denmark", "Dania", "Dinamarca");
            Add("Finland", "Finlandia", "Finlandia");
            Add("Iceland", "Islandia", "Islandia");
            Add("Greece", "Grecja", "Grecia");
            Add("Czechia", "Czechy", "Chequia");
            Add("Hungary", "Węgry", "Hungría");
            Add("Romania", "Rumunia", "Rumanía");
            Add("Bulgaria", "Bułgaria", "Bulgaria");
            Add("Ukraine", "Ukraina", "Ucrania");
            Add("Russia", "Rosja", "Rusia");
            Add("Lithuania", "Litwa", "Lituania");
            Add("Latvia", "Łotwa", "Letonia");
            Add("Estonia", "Estonia", "Estonia");
            Add("Armenia", "Armenia", "Armenia");
            Add("Turkey", "Turcja", "Turquía");
            Add("Japan", "Japonia", "Japón");
            Add("Vietnam", "Wietnam", "Vietnam");
            Add("India", "Indie", "India");
            Add("Nigeria", "Nigeria", "Nigeria");
            Add("Ivory Coast", "Wybrzeże Kości Słoniowej", "Costa de Marfil");
            Add("Mali", "Mali", "Malí");
            Add("Jamaica", "Jamajka", "Jamaica");
            Add("Colombia", "Kolumbia", "Colombia");
            Add("Peru", "Peru", "Perú");
            Add("Chile", "Chile", "Chile");

            // multiplayer
            Add("Same Wi-Fi", "Ta sama sieć Wi-Fi", "Misma Wi-Fi");
            Add("Online", "Online", "En línea");
            Add("Host a game", "Załóż grę", "Crear partida");
            Add("Join a game", "Dołącz do gry", "Unirse a partida");
            Add("Join with a code", "Dołącz kodem", "Unirse con código");
            Add("Join on Wi-Fi", "Dołącz przez Wi-Fi", "Unirse por Wi-Fi");
            Add("Join", "Dołącz", "Unirse");
            Add("Games on this Wi-Fi:", "Gry w tej sieci Wi-Fi:", "Partidas en esta Wi-Fi:");
            Add("Or type the host's address:", "Lub wpisz adres gospodarza:", "O escribe la dirección del anfitrión:");
            Add("Ask the host for their join code", "Poproś gospodarza o kod gry", "Pide al anfitrión su código");
            Add("Code", "Kod", "Código");
            Add("Game room", "Pokój gry", "Sala de juego");
            Add("+ Computer player", "+ Gracz komputerowy", "+ Jugador CPU");
            Add("- Computer player", "- Gracz komputerowy", "- Jugador CPU");
            Add("Start game", "Zacznij grę", "Empezar partida");
            Add("I'm ready", "Jestem gotów", "Estoy listo");
            Add("Not ready", "Nie gotów", "No estoy listo");
            Add("Leave", "Wyjdź", "Salir");
            Add("computer", "komputer", "ordenador");
            Add("ready", "gotów", "listo");
            Add("not ready", "niegotów", "no listo");
            Add("(host)", "(gospodarz)", "(anfitrión)");
            Add("you", "ty", "tú");
            Add("Join code:", "Kod gry:", "Código:");
            Add("On Wi-Fi at", "W sieci Wi-Fi pod adresem", "En la Wi-Fi en");
            // The two ways to play with friends, and Wi-Fi codes
            Add("In the same room", "W tym samym pokoju", "En la misma sala");
            Add("Play with friends anywhere, even in the same room. Host a game and share the join code.",
                "Graj ze znajomymi z dowolnego miejsca, także w tym samym pokoju. Utwórz grę i podaj kod.",
                "Juega con amigos desde cualquier sitio, incluso en la misma sala. Crea una partida y comparte el código.");
            // The card log
            Add("Card log", "Dziennik kart", "Registro de cartas");
            // Passing 8s on, and the spins count
            Add("8s can be passed on", "8 można przekazać", "Los 8 se pueden pasar");
            Add("passing 8s on", "przekazywanie 8", "pasar los 8");
            Add("Only an 8 can pass the skip on", "Tylko 8 przekazuje pominięcie", "Solo un 8 puede pasar el salto");
            Add("Only an 8 or an Ace can pass the skip on", "Tylko 8 lub as przekazuje pominięcie", "Solo un 8 o un as puede pasar el salto");
            Add("{0} is skipping you! Play an 8 or an Ace to pass it on, or take the skip.", "{0} cię pomija! Zagraj 8 lub asa, by to przekazać, albo przyjmij pominięcie.", "¡{0} te salta! Juega un 8 o un as para pasarlo, o acepta el salto.");
            Add("{0} can pass the skip on...", "{0} może przekazać pominięcie...", "{0} puede pasar el salto...");
            Add("{0} is skipping you! Play an 8 to pass it on, or take the skip.", "{0} cię pomija! Zagraj 8, by to przekazać, albo przyjmij pominięcie.", "¡{0} te salta! Juega un 8 para pasarlo, o acepta el salto.");
            Add("TAKE THE SKIP", "PRZYJMIJ POMINIĘCIE", "ACEPTAR EL SALTO");
            Add("PASS IT ON?", "PRZEKAZAĆ?", "¿LO PASAS?");
            Add("PASSED ON! SKIP x{0}", "PRZEKAZANE! POMINIĘCIE x{0}", "¡PASADO! SALTO x{0}");
            Add("passed the skip on (skip x{0})", "przekazuje pominięcie (x{0})", "pasa el salto (x{0})");
            Add("Keep going? Turn over another face-down card (a {0} or a 3 plays too), or END TURN",
                "Dalej? Odkryj kolejną zakrytą kartę ({0} lub 3 też się zagrywa) albo ZAKOŃCZ TURĘ",
                "¿Sigues? Gira otra carta boca abajo (un {0} o un 3 también se juega), o TERMINAR TURNO");
            Add("Keep going: turn over another face-down card (a {0} or a 3 plays too)", "Graj dalej: odkryj kolejną zakrytą kartę ({0} lub 3 też się zagrywa)", "Sigue: gira otra carta boca abajo (un {0} o un 3 también se juega)");
            Add("Keep going: turn over another face-down card (a 3 plays)", "Graj dalej: odkryj kolejną zakrytą kartę (3 się zagrywa)", "Sigue: gira otra carta boca abajo (un 3 se juega)");
            Add("1 SPIN READY", "1 OBRÓT GOTOWY", "1 GIRO LISTO");
            Add("{0} SPINS READY", "{0} OBROTY GOTOWE", "{0} GIROS LISTOS");
            Add("Your table also shows behind the main menu.", "Twój stół widać też za menu głównym.", "Tu mesa también se ve detrás del menú principal.");
            // The arena tables
            Add("Sunset Boulevard", "Bulwar o zachodzie", "Bulevar al atardecer");
            Add("Forest Glade", "Leśna polana", "Claro del bosque");
            Add("Frozen Lake", "Zamarznięte jezioro", "Lago helado");
            Add("Desert Dunes", "Pustynne wydmy", "Dunas del desierto");
            Add("Cherry Blossom", "Kwiat wiśni", "Flor de cerezo");
            Add("Midnight Velvet", "Nocny aksamit", "Terciopelo de medianoche");
            Add("Lava Rock", "Lawa", "Roca volcánica");
            // Monthly rewards
            Add("This week", "Ten tydzień", "Esta semana");
            Add("This month", "Ten miesiąc", "Este mes");
            Add("Day {0} of this month's rewards is waiting!", "Czeka nagroda {0}. dnia tego miesiąca!", "¡Te espera la recompensa del día {0} de este mes!");
            Add("You've collected every reward this month. Amazing!", "Odebrałeś wszystkie nagrody w tym miesiącu. Niesamowite!", "Has conseguido todas las recompensas de este mes. ¡Increíble!");
            Add("Today's monthly reward is collected.", "Dzisiejsza nagroda miesięczna odebrana.", "Ya has recogido la recompensa mensual de hoy.");
            Add("{0} of {1} collected  ·  new calendar in {2}d {3}h", "Odebrano {0} z {1}  ·  nowy kalendarz za {2} d {3} h", "{0} de {1} recogidas  ·  nuevo calendario en {2} d {3} h");
            Add("Next time you play: {0}", "Następnym razem: {0}", "La próxima vez que juegues: {0}");
            Add("One reward for each day you play this month. The days don't have to be in a row, and the best prizes are at the end.",
                "Jedna nagroda za każdy dzień gry w tym miesiącu. Dni nie muszą być pod rząd, a najlepsze nagrody są na końcu.",
                "Una recompensa por cada día que juegues este mes. No tienen que ser días seguidos, y los mejores premios están al final.");
            Add("a free spin", "darmowy obrót", "un giro gratis");
            Add("{0} free spins", "{0} darmowych obrotów", "{0} giros gratis");
            Add("+{0} free spins!", "+{0} darmowych obrotów!", "¡+{0} giros gratis!");
            Add("a free item", "darmowy przedmiot", "un objeto gratis");
            Add("item", "przedmiot", "objeto");
            Add("{0} spins", "{0} obroty", "{0} giros");
            Add("1 SPIN", "1 OBRÓT", "1 GIRO");
            Add("{0} SPINS", "{0} OBROTY", "{0} GIROS");
            Add("SPIN  x{0}", "ZAKRĘĆ  x{0}", "GIRAR  x{0}");
            // Mystery cards
            Add("Mystery cards", "Tajemnicze karty", "Cartas misteriosas");
            Add("You have a pick to place!", "Masz kartę do położenia!", "¡Tienes una carta para colocar!");
            Add("You have {0} picks to place!", "Masz {0} karty do położenia!", "¡Tienes {0} cartas para colocar!");
            Add("Finish a game to earn your next pick.", "Ukończ grę, aby zdobyć kolejną kartę.", "Termina una partida para ganar tu próxima carta.");
            Add("Slot {0}", "Miejsce {0}", "Hueco {0}");
            Add("Unlocks at level {0}", "Odblokowanie na poziomie {0}", "Se desbloquea en el nivel {0}");
            Add("Place a card", "Połóż kartę", "Coloca una carta");
            Add("Empty", "Puste", "Vacío");
            Add("Turn over!", "Odkryj!", "¡Dale la vuelta!");
            Add("Turns over in {0}h {1}m", "Odkrycie za {0} h {1} min", "Se gira en {0} h {1} min");
            Add("Choose a card", "Wybierz kartę", "Elige una carta");
            Add("It goes into a slot face down and turns over in {0} hours.", "Trafi zakryta na miejsce i odkryje się za {0} godzin.", "Irá boca abajo a un hueco y se girará en {0} horas.");
            Add("Not now", "Nie teraz", "Ahora no");
            Add("Sign in", "Zaloguj się", "Iniciar sesión");
            Add("Keep your progress safe?", "Zabezpieczyć postępy?", "¿Guardar tu progreso?");
            Add("Sign in with {0} so your coins, unlocks and progress come with you if you change phones.", "Zaloguj się przez {0}, a monety, odblokowania i postępy przejdą z tobą na nowy telefon.", "Inicia sesión con {0} para que tus monedas, desbloqueos y progreso te acompañen si cambias de teléfono.");
            Add("Placed! It turns over in {0} hours.", "Położona! Odkryje się za {0} godzin.", "¡Colocada! Se girará en {0} horas.");
            Add("a free item from the shop", "darmowy przedmiot ze sklepu", "un objeto gratis de la tienda");
            Add("Finish games to earn picks. Place a card face down and it turns over after {0} hours: the higher the card, the better the prize.",
                "Kończ gry, aby zdobywać karty. Połóż kartę zakrytą, a odkryje się po {0} godzinach: im wyższa karta, tym lepsza nagroda.",
                "Termina partidas para ganar cartas. Coloca una carta boca abajo y se girará tras {0} horas: cuanto más alta, mejor el premio.");
            Add("Mystery card pick earned! Place it from the main menu.", "Zdobyto tajemniczą kartę! Połóż ją w menu głównym.", "¡Has ganado una carta misteriosa! Colócala desde el menú principal.");
            // Seasonal events (App/SeasonalEvents.cs)
            Add("Winter Festival", "Zimowy Festiwal", "Festival de Invierno");
            Add("New Year Sparkle", "Noworoczny Blask", "Brillo de Año Nuevo");
            Add("Sweetheart Week", "Tydzień Zakochanych", "Semana del Amor");
            Add("Lucky Clover", "Szczęśliwa Koniczyna", "Trébol de la Suerte");
            Add("Spring Egg Hunt", "Wiosenne Szukanie Jajek", "Búsqueda de Huevos");
            Add("Summer Splash", "Letni Plusk", "Chapuzón de Verano");
            Add("Halloween Haunt", "Nawiedzone Halloween", "Halloween Embrujado");
            Add("Snow, candy canes and a snowstorm burn", "Śnieg, laski cukrowe i spalenie śnieżycą", "Nieve, bastones de caramelo y una quema de ventisca");
            Add("Gold, glitter and midnight fireworks", "Złoto, brokat i fajerwerki o północy", "Oro, purpurina y fuegos artificiales a medianoche");
            Add("Hearts, roses and love letters", "Serca, róże i listy miłosne", "Corazones, rosas y cartas de amor");
            Add("Shamrocks and a pot of gold", "Koniczynki i garniec złota", "Tréboles y una olla de oro");
            Add("Painted eggs and spring blossom", "Malowane jajka i wiosenne kwiaty", "Huevos pintados y flores de primavera");
            Add("Beach days, ice lollies and sunshine", "Plaża, lody na patyku i słońce", "Días de playa, polos y sol");
            Add("Pumpkins, haunted eyes and a swarm of bats", "Dynie, nawiedzone oczy i rój nietoperzy", "Calabazas, ojos embrujados y un enjambre de murciélagos");
            Add("Sparklers, embers and a roaring bonfire", "Zimne ognie, żar i wielkie ognisko", "Bengalas, brasas y una gran hoguera");
            Add("Candy Cane", "Laska Cukrowa", "Bastón de Caramelo");
            Add("Snowfall", "Opady Śniegu", "Nevada");
            Add("Holly Wreath", "Wieniec Ostrokrzewu", "Corona de Acebo");
            Add("Snowstorm", "Śnieżyca", "Ventisca");
            Add("Gold Confetti", "Złote Konfetti", "Confeti Dorado");
            Add("Midnight Fireworks", "Fajerwerki o Północy", "Fuegos de Medianoche");
            Add("Countdown", "Odliczanie", "Cuenta Atrás");
            Add("Love Letters", "Listy Miłosne", "Cartas de Amor");
            Add("Heartbeat", "Bicie Serca", "Latido");
            Add("Red Rose", "Czerwona Róża", "Rosa Roja");
            Add("Shamrock", "Koniczynka", "Trébol");
            Add("Pot of Gold", "Garniec Złota", "Olla de Oro");
            Add("Four-Leaf", "Czterolistna", "Cuatro Hojas");
            Add("Pastel Picnic", "Pastelowy Piknik", "Picnic Pastel");
            Add("Egg Hunt", "Szukanie Jajek", "Caza de Huevos");
            Add("Spring Bloom", "Wiosenny Rozkwit", "Flor de Primavera");
            Add("Beach Day", "Dzień na Plaży", "Día de Playa");
            Add("Ice Lolly", "Lody na Patyku", "Polo Helado");
            Add("Sunshine", "Słoneczko", "Rayo de Sol");
            Add("Cobweb Night", "Noc Pajęczyn", "Noche de Telarañas");
            Add("Pumpkin Patch", "Grządka Dyń", "Huerto de Calabazas");
            Add("Haunted Eyes", "Nawiedzone Oczy", "Ojos Embrujados");
            Add("Bat Swarm", "Rój Nietoperzy", "Enjambre de Murciélagos");
            Add("Sparkler", "Zimne Ognie", "Bengala");
            Add("Bonfire", "Ognisko", "Hoguera");
            Add("Ember Ring", "Pierścień Żaru", "Anillo de Brasas");
            Add("SNOWSTORM!", "ŚNIEŻYCA!", "¡VENTISCA!");
            Add("BATS!", "NIETOPERZE!", "¡MURCIÉLAGOS!");
            Add("{0} reward", "Nagroda: {0}", "Premio: {0}");
            Add("{0}: {1} more games for the next reward", "{0}: jeszcze {1} gier do następnej nagrody", "{0}: {1} partidas más para el próximo premio");
            Add("{0}: 1 more game for the next reward!", "{0}: jeszcze 1 gra do następnej nagrody!", "{0}: ¡1 partida más para el próximo premio!");
            Add("Ends in {0}d {1}h", "Koniec za {0} d {1} godz.", "Termina en {0} d {1} h");
            Add("{0} games finished", "Ukończone gry: {0}", "{0} partidas terminadas");
            Add("{0} games", "{0} gier", "{0} partidas");
            Add("1 game", "1 gra", "1 partida");
            Add("Welcome gift", "Prezent na start", "Regalo de bienvenida");
            Add("{0} days left", "Zostało dni: {0}", "Quedan {0} días");
            Add("Last day!", "Ostatni dzień!", "¡Último día!");
            Add("Every game you finish counts, in any mode. Event rewards can't be bought, they're yours for good once earned, and the event comes back every year.",
                "Liczy się każda ukończona gra, w każdym trybie. Nagród z wydarzeń nie można kupić, zostają z tobą na zawsze, a wydarzenie wraca co roku.",
                "Cuenta cada partida que termines, en cualquier modo. Los premios del evento no se pueden comprar, son tuyos para siempre y el evento vuelve cada año.");
            // Sharing the join code, and the rating question
            Add("Share code", "Udostępnij kod", "Compartir código");
            Add("Copy", "Kopiuj", "Copiar");
            Add("Paste", "Wklej", "Pegar");
            Add("Copied {0}! Paste it to your friends. The room stays open while you do.", "Skopiowano {0}! Wklej go znajomym. Pokój pozostaje otwarty.", "¡{0} copiado! Pégalo a tus amigos. La sala sigue abierta mientras tanto.");
            Add("No code to paste. Copy the code from your friend's message first.", "Brak kodu do wklejenia. Najpierw skopiuj kod z wiadomości od znajomego.", "No hay código para pegar. Primero copia el código del mensaje de tu amigo.");
            Add("Reopening the room (same code)...", "Ponowne otwieranie pokoju (ten sam kod)...", "Reabriendo la sala (mismo código)...");
            Add("Getting back into the room...", "Wracanie do pokoju...", "Volviendo a la sala...");
            Add("The room was reopened with a new code. Share it again.", "Pokój otwarto ponownie z nowym kodem. Udostępnij go jeszcze raz.", "La sala se reabrió con un código nuevo. Compártelo otra vez.");
            Add("Share the join code", "Udostępnij kod dołączenia", "Compartir el código");
            Add("Play Shedhead with me! Open the game, tap Multiplayer, then Join with a code and type {0}",
                "Zagraj ze mną w Shedhead! Otwórz grę, wybierz Gra wieloosobowa, potem Dołącz kodem i wpisz {0}",
                "¡Juega a Shedhead conmigo! Abre el juego, toca Multijugador, luego Unirse con código y escribe {0}");
            Add("Get the game:", "Pobierz grę:", "Consigue el juego:");
            Add("Copied! Paste it in a message to your friends.", "Skopiowano! Wklej to w wiadomości do znajomych.", "¡Copiado! Pégalo en un mensaje a tus amigos.");
            Add("Enjoying Shedhead?", "Podoba ci się Shedhead?", "¿Te gusta Shedhead?");
            Add("We'd love to know how you're finding it.", "Chętnie dowiemy się, jak ci się gra.", "Nos encantaría saber qué te parece.");
            Add("Yes, I love it!", "Tak, uwielbiam!", "¡Sí, me encanta!");
            Add("Not really", "Nie bardzo", "No mucho");
            Add("Brilliant!", "Świetnie!", "¡Genial!");
            Add("Would you give us a quick rating? It really helps a small game get found.", "Wystawisz nam szybką ocenę? To bardzo pomaga małej grze dotrzeć do graczy.", "¿Nos dejas una valoración rápida? Ayuda mucho a que un juego pequeño se conozca.");
            Add("Rate now", "Oceń teraz", "Valorar ahora");
            Add("Maybe later", "Może później", "Quizá luego");
            Add("Sorry to hear that", "Przykro nam", "Lo sentimos");
            Add("Tell us what to make better and we'll read every message.", "Napisz, co poprawić, a przeczytamy każdą wiadomość.", "Dinos qué mejorar y leeremos cada mensaje.");
            Add("Send feedback", "Wyślij opinię", "Enviar comentarios");
            Add("Rate Shedhead", "Oceń Shedhead", "Valorar Shedhead");
            // Main menu corners
            Add("Free coins", "Darmowe monety", "Monedas gratis");
            Add("Play online to add friends", "Zagraj online, aby dodać znajomych", "Juega online para añadir amigos");
            Add("You're top this week!", "Prowadzisz w tym tygodniu!", "¡Vas primero esta semana!");
            Add("Top: {0} ({1} pts)", "Prowadzi: {0} ({1} pkt)", "Primero: {0} ({1} pts)");
            Add("No bonus available right now. Try again in a minute.", "Bonus jest teraz niedostępny. Spróbuj za minutę.", "No hay bonificación ahora mismo. Inténtalo en un minuto.");
            Add("The ad was closed before the end, so no coins this time. Watch it to the end to get them.", "Reklama została zamknięta przed końcem, więc tym razem bez monet. Obejrzyj ją do końca, aby je dostać.", "El anuncio se cerró antes del final, así que esta vez no hay monedas. Míralo hasta el final para conseguirlas.");
            Add("The ad was closed before the end, so no coins this time.", "Reklama została zamknięta przed końcem, więc tym razem bez monet.", "El anuncio se cerró antes del final, así que esta vez no hay monedas.");
            Add("Daily bonus", "Dzienny bonus", "Bonificación diaria");
            Add("{0} of {1} done", "Ukończono {0} z {1}", "{0} de {1} hechos");
            Add("Collected!", "Odebrano!", "¡Conseguido!");
            Add("+{0} coins  +{1} XP", "+{0} monet  +{1} XP", "+{0} monedas  +{1} XP");
            Add("Finish all 3 to win the bonus.", "Ukończ wszystkie 3, aby zdobyć bonus.", "Completa los 3 para ganar la bonificación.");
            Add("Colour-blind", "Daltonizm", "Daltonismo");
            Add("Menu colour", "Kolor menu", "Color del menú");

            // daily deals, streak freezes, welcome back
            Add("Daily deals", "Okazje dnia", "Ofertas del día");
            Add("Up to {0}% off today", "Dziś do {0}% taniej", "Hoy hasta un {0}% menos");
            Add("Deal of the day", "Okazja dnia", "Oferta del día");
            Add("Today's deals change in {0}h {1}m.", "Dzisiejsze okazje zmienią się za {0} godz. {1} min.", "Las ofertas de hoy cambian en {0} h {1} min.");
            Add("Streak freezes", "Zamrożenia serii", "Congeladores de racha");
            Add("Streak freeze earned!", "Zdobyto zamrożenie serii!", "¡Congelador de racha conseguido!");
            Add("It keeps your day streak going if you miss a day.", "Utrzyma twoją serię dni, jeśli opuścisz dzień.", "Mantiene tu racha de días si te saltas un día.");
            Add("Streak freezes: {0} of {1} (full). Each one keeps your streak going if you miss a day.",
                "Zamrożenia serii: {0} z {1} (pełne). Każde utrzyma serię, jeśli opuścisz dzień.",
                "Congeladores de racha: {0} de {1} (lleno). Cada uno mantiene tu racha si te saltas un día.");
            Add("Streak freezes: {0} of {1}. Each one keeps your streak going if you miss a day.",
                "Zamrożenia serii: {0} z {1}. Każde utrzyma serię, jeśli opuścisz dzień.",
                "Congeladores de racha: {0} de {1}. Cada uno mantiene tu racha si te saltas un día.");
            Add("Finish all 3 daily challenges on {0} days to earn one ({1} of {0}).",
                "Ukończ wszystkie 3 wyzwania dnia przez {0} dni, aby zdobyć kolejne ({1} z {0}).",
                "Completa los 3 retos diarios en {0} días para conseguir uno ({1} de {0}).");
            Add("Streak saved!", "Seria uratowana!", "¡Racha salvada!");
            Add("You missed a day, so a streak freeze kept your {0}-day streak going.",
                "Opuściłeś dzień, więc zamrożenie utrzymało twoją serię {0} dni.",
                "Te saltaste un día, así que un congelador mantuvo tu racha de {0} días.");
            Add("You missed {0} days, so {0} streak freezes kept your {1}-day streak going.",
                "Opuściłeś {0} dni, więc {0} zamrożenia utrzymały twoją serię {1} dni.",
                "Te saltaste {0} días, así que {0} congeladores mantuvieron tu racha de {1} días.");
            Add("Streak freezes left: {0} of {1}.", "Pozostałe zamrożenia: {0} z {1}.", "Congeladores restantes: {0} de {1}.");
            Add("Great!", "Super!", "¡Genial!");
            Add("Welcome back!", "Witaj ponownie!", "¡Bienvenido de nuevo!");
            Add("We missed you! You've been away for {0} days, so here's a gift:",
                "Tęskniliśmy! Nie było cię {0} dni, więc mamy dla ciebie prezent:",
                "¡Te echábamos de menos! Has estado fuera {0} días, así que aquí tienes un regalo:");
            Add("Red-green", "Czerwono-zielony", "Rojo-verde");
            Add("Blue-yellow", "Niebiesko-żółty", "Azul-amarillo");
            Add("Finish a game to earn a pick (when you have an empty slot). Choose one of {0} face-down cards: it turns over after {1} hours. Every card is dealt at random from a normal 52-card deck, so each value has the same 1 in 13 chance.",
                "Ukończ grę, aby zdobyć kartę (gdy masz wolne miejsce). Wybierz jedną z {0} zakrytych kart: odkryje się po {1} godzinach. Każda karta jest losowana ze zwykłej talii 52 kart, więc każda wartość ma taką samą szansę 1 na 13.",
                "Termina una partida para ganar una carta (si tienes un hueco libre). Elige una de {0} cartas boca abajo: se girará tras {1} horas. Cada carta sale al azar de una baraja normal de 52, así que cada valor tiene la misma probabilidad de 1 entre 13.");
            Add("Slots: 1 to start, 2 from level {0}, 3 from level {1}.", "Miejsca: 1 na start, 2 od poziomu {0}, 3 od poziomu {1}.", "Huecos: 1 al empezar, 2 desde el nivel {0}, 3 desde el nivel {1}.");
            Add("Log", "Log", "Log");
            Add("All", "Wszyscy", "Todos");
            Add("Turn {0}", "Tura {0}", "Turno {0}");
            Add("No cards played yet.", "Nie zagrano jeszcze żadnej karty.", "Aún no se ha jugado ninguna carta.");
            Add("played", "zagrywa", "juega");
            Add("turned over", "odkrywa", "gira");
            Add("picked up the pile ({0} cards)", "bierze stos ({0} kart)", "recoge el montón ({0} cartas)");
            Add("chose to pick up the pile ({0} cards)", "postanawia wziąć stos ({0} kart)", "decide recoger el montón ({0} cartas)");
            Add("took {0} with the pile", "bierze {0} ze stosem", "se lleva {0} con el montón");
            Add("burned the pile ({0} cards)", "pali stos ({0} kart)", "quema el montón ({0} cartas)");
            Add("skipped {0}", "pomija: {0}", "salta a {0}");
            Add("reversed the direction", "zmienia kierunek", "invierte el sentido");
            Add("reset the pile with a 2", "resetuje stos dwójką", "reinicia el montón con un 2");
            Add("called HIGHER than 7", "wybiera WYŻEJ niż 7", "canta MAYOR que 7");
            Add("called LOWER than 7", "wybiera NIŻEJ niż 7", "canta MENOR que 7");
            Add("used the Ace as {0}", "używa asa jako {0}", "usa el As como {0}");
            Add("burned with the Ace", "pali asem", "quema con el As");
            Add("drew {0}", "dobiera {0}", "roba {0}");
            Add("took {0} into their hand", "bierze {0} do ręki", "se lleva {0} a la mano");
            Add("finished {0}", "kończy: {0}", "termina {0}");
            Add("ran out of time", "skończył się czas", "se quedó sin tiempo");
            Add("Card log button", "Przycisk dziennika kart", "Botón del registro de cartas");
            Add("Card log: a list of every card played this game (tap Log at the side of the table). Off hides the button.",
                "Dziennik kart: lista wszystkich zagranych kart (dotknij Log z boku stołu). Wył. ukrywa przycisk.",
                "Registro de cartas: una lista de todas las cartas jugadas (toca Log al lado de la mesa). Desactivado oculta el botón.");
            Add("Anywhere", "Gdziekolwiek", "Desde cualquier sitio");
            Add("Everyone on the same Wi-Fi. No internet needed. Join with the host's 4-digit code.",
                "Wszyscy w tej samej sieci Wi-Fi. Bez internetu. Dołącz 4-cyfrowym kodem hosta.",
                "Todos en la misma Wi-Fi. No hace falta internet. Únete con el código de 4 cifras del anfitrión.");
            Add("Friends anywhere, over the internet. The host shares a join code.",
                "Znajomi z dowolnego miejsca, przez internet. Host podaje kod.",
                "Amigos desde cualquier sitio, por internet. El anfitrión comparte un código.");
            Add("1. The host's 4-digit code:", "1. 4-cyfrowy kod hosta:", "1. Código de 4 cifras del anfitrión:");
            Add("2. Tap their game:", "2. Dotknij jego gry:", "2. Toca su partida:");
            Add("Game not in the list? Type the address on the host's screen:", "Nie ma gry na liście? Wpisz adres z ekranu hosta:", "¿No sale la partida? Escribe la dirección de la pantalla del anfitrión:");
            Add("First type the 4-digit code from the host's screen.", "Najpierw wpisz 4-cyfrowy kod z ekranu hosta.", "Primero escribe el código de 4 cifras de la pantalla del anfitrión.");
            Add("Wi-Fi code:", "Kod Wi-Fi:", "Código Wi-Fi:");
            Add("Couldn't reach that game. Check your internet and try again.", "Nie można połączyć się z grą. Sprawdź internet i spróbuj ponownie.", "No se pudo conectar con esa partida. Revisa tu internet e inténtalo de nuevo.");
            Add("Wrong Wi-Fi code. Ask the host for the 4-digit code on their screen.", "Zły kod Wi-Fi. Poproś hosta o 4-cyfrowy kod z jego ekranu.", "Código Wi-Fi incorrecto. Pide al anfitrión el código de 4 cifras de su pantalla.");
            Add("Connected on Wi-Fi", "Połączono przez Wi-Fi", "Conectado por Wi-Fi");
            Add("Looking for games...", "Szukanie gier...", "Buscando partidas...");
            Add("Looking for games... (the host must be on the same Wi-Fi)", "Szukanie gier... (gospodarz musi być w tej samej sieci Wi-Fi)", "Buscando partidas... (el anfitrión debe estar en la misma Wi-Fi)");
            Add("Connecting to {0}...", "Łączenie z {0}...", "Conectando con {0}...");
            Add("Creating an online game...", "Tworzenie gry online...", "Creando partida en línea...");
            Add("Joining...", "Dołączanie...", "Uniéndose...");
            Add("Couldn't reach that game. Are you on the same Wi-Fi?", "Nie można połączyć się z grą. Czy jesteście w tej samej sieci Wi-Fi?", "No se pudo llegar a esa partida. ¿Estáis en la misma Wi-Fi?");
            Add("Couldn't reach that game.", "Nie można połączyć się z grą.", "No se pudo llegar a esa partida.");
            Add("Couldn't start hosting on this network.", "Nie można założyć gry w tej sieci.", "No se pudo crear la partida en esta red.");
            Add("Couldn't connect to {0}", "Nie można połączyć się z {0}", "No se pudo conectar con {0}");
            Add("Couldn't create an online game. {0}", "Nie udało się utworzyć gry online. {0}", "No se pudo crear la partida en línea. {0}");
            Add("Couldn't join that game. Check the code. {0}", "Nie udało się dołączyć. Sprawdź kod. {0}", "No se pudo unir a esa partida. Revisa el código. {0}");
            Add("(The game isn't linked to Unity Cloud yet - see Docs/Multiplayer-Setup.md.)", "(Gra nie jest jeszcze połączona z Unity Cloud - zob. Docs/Multiplayer-Setup.md.)", "(El juego aún no está vinculado a Unity Cloud - ver Docs/Multiplayer-Setup.md.)");
            Add("That game has already started.", "Ta gra już się zaczęła.", "Esa partida ya ha empezado.");
            Add("That game is full.", "Ta gra jest pełna.", "Esa partida está llena.");
            Add("The host left the game.", "Gospodarz opuścił grę.", "El anfitrión ha salido de la partida.");
            Add("Lost connection to the host.", "Utracono połączenie z gospodarzem.", "Se perdió la conexión con el anfitrión.");
            Add("Your Shedhead is older than the host's. Update the game to join.", "Twój Shedhead jest starszy niż u gospodarza. Zaktualizuj grę, aby dołączyć.", "Tu Shedhead es más antiguo que el del anfitrión. Actualiza el juego para unirte.");
            Add("The host's Shedhead is older than yours. Ask them to update the game.", "Shedhead gospodarza jest starszy niż twój. Poproś go o aktualizację gry.", "El Shedhead del anfitrión es más antiguo que el tuyo. Pídele que actualice el juego.");
            Add("{0} lost connection. A computer player is playing for them.", "{0} stracił(a) połączenie. Komputer gra za niego/nią.", "{0} perdió la conexión. Un jugador de la computadora juega por él/ella.");
            Add("{0} is back", "{0} wrócił(a)", "{0} ha vuelto");
            Add("Connection lost", "Utracono połączenie", "Conexión perdida");
            Add("Reconnecting... A computer player is playing for you until you're back.", "Łączenie ponownie... Do twojego powrotu komputer gra za ciebie.", "Reconectando... Un jugador de la computadora juega por ti hasta que vuelvas.");
            Add("You're back in the game", "Wróciłeś do gry", "Has vuelto a la partida");
            Add("Reconnecting... Everyone can get back in once you're connected again.", "Łączenie ponownie... Wszyscy mogą wrócić, gdy znów będziesz połączony.", "Reconectando... Todos podrán volver cuando te conectes de nuevo.");
            Add("Back online: other players can rejoin", "Znów online: pozostali gracze mogą wrócić", "De nuevo en línea: los demás pueden volver");
            Add("Lost connection to the internet.", "Utracono połączenie z internetem.", "Se perdió la conexión a internet.");
            Add("{0}'s game   (1 player)", "Gra: {0}   (1 gracz)", "Partida de {0}   (1 jugador)");
            Add("{0}'s game   ({1} players)", "Gra: {0}   (graczy: {1})", "Partida de {0}   ({1} jugadores)");
            Add("Waiting for players to join (or add computer players)", "Czekanie na graczy (lub dodaj graczy komputerowych)", "Esperando jugadores (o añade jugadores CPU)");
            Add("{0} players. Everyone is ready!", "Graczy: {0}. Wszyscy gotowi!", "{0} jugadores. ¡Todos listos!");
            Add("Waiting for everyone to be ready", "Czekanie, aż wszyscy będą gotowi", "Esperando a que todos estén listos");
            Add("Waiting for the host to start (1 person here)", "Czekanie na start gospodarza (1 osoba)", "Esperando a que empiece el anfitrión (1 persona)");
            Add("Waiting for the host to start ({0} people here)", "Czekanie na start gospodarza (osób: {0})", "Esperando a que empiece el anfitrión ({0} personas)");

            // the table
            Add("Deck", "Talia", "Mazo");
            Add("Deck empty", "Talia pusta", "Mazo vacío");
            Add("Pile", "Stos", "Montón");
            Add("Pile empty", "Stos pusty", "Montón vacío");
            Add("Play goes clockwise", "Gra idzie zgodnie z ruchem wskazówek", "Se juega en sentido horario");
            Add("Play goes anticlockwise", "Gra idzie przeciwnie do ruchu wskazówek", "Se juega en sentido antihorario");
            Add("View pile", "Pokaż stos", "Ver montón");
            Add("Menu", "Menu", "Menú");
            Add("Paused", "Pauza", "Pausa");
            Add("Resume", "Wznów", "Continuar");
            Add("Restart", "Od nowa", "Reiniciar");
            Add("Main Menu", "Menu główne", "Menú principal");
            Add("Leave game", "Opuść grę", "Salir de la partida");
            Add("PLAY", "ZAGRAJ", "JUGAR");
            Add("PLAY CARD", "ZAGRAJ KARTĘ", "JUGAR CARTA");
            Add("PLAY {0} CARDS", "ZAGRAJ KARTY: {0}", "JUGAR {0} CARTAS");
            Add("PICK UP PILE", "WEŹ STOS", "RECOGER MONTÓN");
            Add("Speed 1x", "Tempo 1x", "Velocidad 1x");
            Add("Speed x{0}", "Tempo x{0}", "Velocidad x{0}");
            Add("HIGHER", "WYŻEJ", "MAYOR");
            Add("LOWER", "NIŻEJ", "MENOR");
            Add("You played a 7. The next player must play...", "Zagrałeś 7. Następny gracz musi zagrać...", "Has jugado un 7. El siguiente jugador debe jugar...");
            Add("BURN THE PILE (Ace as 10)", "SPAL STOS (As jako 10)", "QUEMAR EL MONTÓN (As como 10)");
            Add("Your Ace counts as... (LOWER than 7 was called)", "Twój As liczy się jako... (wybrano NIŻEJ niż 7)", "Tu As vale... (se pidió MENOR que 7)");
            Add("Your Ace counts as... (it must match or beat the pile)", "Twój As liczy się jako... (musi być równy lub wyższy)", "Tu As vale... (debe igualar o superar el montón)");

            Add("Waiting for the host to deal...", "Czekanie, aż gospodarz rozda karty...", "Esperando a que el anfitrión reparta...");
            Add("Game over", "Koniec gry", "Fin de la partida");
            Add("{0} is calling higher or lower...", "{0} wybiera: wyżej czy niżej...", "{0} elige mayor o menor...");
            Add("{0} is choosing how to use the Ace...", "{0} decyduje, jak użyć Asa...", "{0} decide cómo usar el As...");
            Add("{0}'s turn", "Tura: {0}", "Turno de {0}");
            Add("Call HIGHER or LOWER for the next player", "Wybierz WYŻEJ lub NIŻEJ dla następnego gracza", "Elige MAYOR o MENOR para el siguiente jugador");
            Add("Choose what your Ace counts as", "Wybierz, jako co liczy się Twój As", "Elige cuánto vale tu As");
            Add("You picked up an Ace! Play it now to keep the run going, or keep hold of it for later?",
                "Masz Asa! Zagrasz go teraz, żeby kontynuować serię, czy zachowasz go na później?",
                "¡Has cogido un As! ¿Lo juegas ahora para seguir la racha o te lo guardas para más tarde?");
            Add("PLAY IT", "ZAGRAJ GO", "JUGARLO");
            Add("KEEP IT", "ZACHOWAJ", "GUARDARLO");
            Add("White", "Biały", "Blanco");
            Add("Sky", "Niebo", "Cielo");
            // New pictures
            Add("Snowflake", "Płatek śniegu", "Copo de nieve");
            Add("Leaf", "Liść", "Hoja");
            Add("Fish", "Rybka", "Pez");
            Add("Ice Cream", "Lody", "Helado");
            Add("Mushroom", "Grzybek", "Seta");
            Add("Dice", "Kostka", "Dado");
            Add("Anchor", "Kotwica", "Ancla");
            Add("Owl", "Sowa", "Búho");
            Add("Pizza", "Pizza", "Pizza");
            Add("Bee", "Pszczoła", "Abeja");
            Add("Duck", "Kaczuszka", "Patito");
            Add("Wizard Hat", "Kapelusz czarodzieja", "Sombrero de mago");
            Add("Cowboy Hat", "Kapelusz kowbojski", "Sombrero vaquero");
            Add("Horseshoe", "Podkowa", "Herradura");
            Add("Cactus", "Kaktus", "Cactus");
            Add("Sheriff Star", "Gwiazda szeryfa", "Estrella de sheriff");
            Add("Headphones", "Słuchawki", "Auriculares");
            Add("Vinyl Record", "Płyta winylowa", "Disco de vinilo");
            Add("Guitar", "Gitara", "Guitarra");
            Add("Treble Clef", "Klucz wiolinowy", "Clave de sol");
            // New frames
            Add("Copper", "Miedź", "Cobre");
            Add("Lilac", "Liliowy", "Lila");
            Add("Coral", "Koral", "Coral");
            Add("Sweethearts", "Serduszka", "Corazoncitos");
            Add("Golden Hearts", "Złote serca", "Corazones dorados");
            Add("Starry", "Gwiaździsty", "Estrellado");
            Add("Silver Stars", "Srebrne gwiazdy", "Estrellas plateadas");
            Add("Chequered Flag", "Flaga w kratkę", "Bandera a cuadros");
            Add("Picnic", "Piknik", "Pícnic");
            Add("Sailor's Rope", "Lina żeglarska", "Cuerda marinera");
            Add("Golden Rope", "Złota lina", "Cuerda dorada");
            Add("Berry", "Jagoda", "Baya");
            Add("Lagoon", "Laguna", "Laguna");
            Add("Caution", "Uwaga", "Precaución");
            Add("Storm", "Burza", "Tormenta");
            Add("Love Pulse", "Puls miłości", "Pulso de amor");
            Add("Starlight", "Blask gwiazd", "Luz de estrellas");
            Add("Getting the table ready…", "Przygotowujemy stół…", "Preparando la mesa…");
            Add("Shuffling the cards", "Tasujemy karty", "Barajando las cartas");
            Add("Play the Ace to keep the run going, or keep it for later?", "Zagrasz Asa, żeby kontynuować serię, czy zachowasz go na później?", "¿Juegas el As para seguir la racha o lo guardas para más tarde?");
            Add("You picked up a 3! Play it now to keep the run going, or keep hold of it for later?",
                "Masz trójkę! Zagrasz ją teraz, żeby kontynuować serię, czy zachowasz na później?",
                "¡Has cogido un 3! ¿Lo juegas ahora para seguir la racha o te lo guardas para más tarde?");
            Add("Play the 3 to keep the run going, or keep it for later?", "Zagrasz trójkę, żeby kontynuować serię, czy zachowasz ją na później?", "¿Juegas el 3 para seguir la racha o lo guardas para más tarde?");
            Add("No card can be played. Pick up the pile.", "Nie możesz zagrać żadnej karty. Weź stos.", "No puedes jugar ninguna carta. Recoge el montón.");
            Add("Your turn: tap a face-down card", "Twoja tura: dotknij zakrytej karty", "Tu turno: toca una carta boca abajo");
            Add("Your turn: play a face-up card ({0})", "Twoja tura: zagraj odkrytą kartę ({0})", "Tu turno: juega una carta boca arriba ({0})");
            Add("Your turn: play {0}, or pick up the pile", "Twoja tura: zagraj {0} albo weź stos", "Tu turno: juega {0} o recoge el montón");
            Add("It's an Ace, and it's your last card! Play it now to finish, or keep hold of it?",
                "To As i Twoja ostatnia karta! Zagrasz go teraz, żeby skończyć, czy zachowasz?", "¡Es un As y es tu última carta! ¿Lo juegas ahora para terminar o te lo guardas?");
            Add("It's a 3, and it's your last card! Play it now to finish, or keep hold of it?",
                "To 3 i Twoja ostatnia karta! Zagrasz ją teraz, żeby skończyć, czy zachowasz?", "¡Es un 3 y es tu última carta! ¿Lo juegas ahora para terminar o te lo guardas?");
            Add("Your turn: play {0}", "Twoja tura: zagraj {0}", "Tu turno: juega {0}");
            Add("Hand sorted by rank", "Karty ułożone wg wartości", "Mano ordenada por valor");
            Add("Hand sorted by suit", "Karty ułożone wg koloru", "Mano ordenada por palo");
            Add("Next: HIGHER than 7", "Dalej: WYŻEJ niż 7", "Siguiente: MAYOR que 7");
            Add("Next: LOWER than 7", "Dalej: NIŻEJ niż 7", "Siguiente: MENOR que 7");
            Add("Ace counts as {0}", "As liczy się jako {0}", "El As vale {0}");
            Add("{0} left. A computer player takes over.", "{0} wyszedł. Gra za niego komputer.", "{0} se fue. Un jugador CPU ocupa su lugar.");

            // announcements
            Add("BURN!", "SPALONE!", "¡QUEMADO!");
            Add("The pile is burned!", "Stos spalony!", "¡Montón quemado!");
            Add("The pile is burned! You go again", "Stos spalony! Grasz jeszcze raz", "¡Montón quemado! Vuelves a jugar");
            Add("The pile is burned! {0} goes again", "Stos spalony! {0} gra jeszcze raz", "¡Montón quemado! {0} vuelve a jugar");
            Add("SPLASH!", "PLUSK!", "¡SPLASH!");
            Add("YEEHAW!", "JIHAA!", "¡YIJA!");
            Add("CRESCENDO!", "CRESCENDO!", "¡CRESCENDO!");
            Add("TOP CORNER!", "W OKIENKO!", "¡POR LA ESCUADRA!");
            Add("SCREAMER!", "PETARDA!", "¡GOLAZO!");
            Add("GOAL!", "GOL!", "¡GOL!");
            Add("OVERLOAD!", "PRZECIĄŻENIE!", "¡SOBRECARGA!");
            Add("INFERNO!", "PIEKŁO!", "¡INFIERNO!");
            Add("STRIKE!", "UDERZENIE!", "¡GOLPE!");
            Add("FROZEN!", "ZAMROŻONE!", "¡CONGELADO!");
            Add("HAZARD!", "SKAŻENIE!", "¡PELIGRO!");
            Add("THUNDER!", "GRZMOT!", "¡TRUENO!");
            Add("KABOOM!", "KABUM!", "¡KABUM!");
            Add("PURIFIED!", "OCZYSZCZONE!", "¡PURIFICADO!");
            Add("VANISHED!", "ZNIKNĘŁO!", "¡DESAPARECIDO!");
            Add("WHOOSH!", "SZUUU!", "¡ZAS!");
            Add("SHATTER!", "ROZPRYSK!", "¡ESTALLIDO!");
            Add("SEEN!", "WIDZĘ CIĘ!", "¡TE VEO!");
            // The violet set and the all-seeing set
            Add("Violet Dominion", "Fioletowe Władztwo", "Dominio Violeta");
            Add("Chrysalis", "Poczwarka", "Crisálida");
            Add("The All-Seeing", "Wszechwidzący", "El que todo lo ve");
            Add("Thousand Eyes", "Tysiąc Oczu", "Mil Ojos");
            Add("Violet Rift", "Fioletowa Szczelina", "Grieta Violeta");
            Add("All-Seeing", "Wszechwidzące oko", "Ojo que todo lo ve");
            Add("Lv {0}", "Poz. {0}", "Nv {0}");
            // Friends and the weekly leaderboard
            Add("Friends", "Znajomi", "Amigos");
            // Crews
            Add("Crew", "Ekipa", "Grupo");
            Add("Crews", "Ekipy", "Grupos");
            Add("Crew {0}", "Ekipa {0}", "Grupo {0}");
            Add("Give your Crew a name.", "Nadaj ekipie nazwę.", "Ponle un nombre a tu grupo.");
            Add("The tag needs {0} to {1} letters or numbers.", "Skrót musi mieć od {0} do {1} liter lub cyfr.", "La etiqueta necesita de {0} a {1} letras o números.");
            Add("That doesn't look like a Crew code. It looks like ACE-7K3M9Q.", "To nie wygląda na kod ekipy. Kod wygląda tak: ACE-7K3M9Q.", "Eso no parece un código de grupo. Es así: ACE-7K3M9Q.");
            Add("You're already in this Crew.", "Już jesteś w tej ekipie.", "Ya estás en este grupo.");
            Add("Crew streak: {0} days in a row!", "Seria ekipy: {0} dni z rzędu!", "Racha del grupo: ¡{0} días seguidos!");
            Add("Crew goal complete! +{0} free wheel spins", "Cel ekipy osiągnięty! +{0} darmowe obroty koła", "¡Objetivo del grupo cumplido! +{0} giros gratis de la ruleta");
            Add("Crew goal: {0} / {1} games together this week", "Cel ekipy: {0} / {1} wspólnych gier w tym tygodniu", "Objetivo del grupo: {0} / {1} partidas juntos esta semana");
            Add("Crew battle won! [{0}] beat {1}", "Bitwa ekip wygrana! [{0}] pokonali {1}", "¡Batalla de grupos ganada! [{0}] venció a {1}");
            Add("Crew battle: [{0}] beat [{1}] this time", "Bitwa ekip: tym razem [{0}] pokonali [{1}]", "Batalla de grupos: esta vez [{0}] venció a [{1}]");
            Add("Crew bonus: +{0}% coins and XP (1 Crewmate)", "Bonus ekipy: +{0}% monet i XP (1 osoba z ekipy)", "Bonus de grupo: +{0}% de monedas y XP (1 compañero)");
            Add("Crew bonus: +{0}% coins and XP ({1} Crewmates)", "Bonus ekipy: +{0}% monet i XP (osoby z ekipy: {1})", "Bonus de grupo: +{0}% de monedas y XP ({1} compañeros)");
            Add("Team up with your friends! Play online together for bonus coins and XP: +{0}% with one Crewmate, +{1}% with two or more.", "Połącz siły ze znajomymi! Grajcie razem online, by dostać więcej monet i XP: +{0}% z jedną osobą z ekipy, +{1}% z dwiema lub więcej.", "¡Únete a tus amigos! Jugad juntos en línea para ganar más monedas y XP: +{0}% con un compañero, +{1}% con dos o más.");
            Add("Every week: a Crew goal ({0} games together for {1} free wheel spins), a Crew streak, Crew battles and a Crew leaderboard.", "Co tydzień: cel ekipy ({0} wspólnych gier za {1} darmowe obroty koła), seria ekipy, bitwy ekip i ranking ekip.", "Cada semana: un objetivo de grupo ({0} partidas juntos por {1} giros gratis), una racha de grupo, batallas de grupos y una clasificación de grupos.");
            Add("Start a Crew", "Załóż ekipę", "Crea un grupo");
            Add("Crew name", "Nazwa ekipy", "Nombre del grupo");
            Add("Tag (2-4)", "Skrót (2-4)", "Etiqueta (2-4)");
            Add("Colour", "Kolor", "Color");
            Add("Create Crew", "Załóż ekipę", "Crear grupo");
            Add("Join a friend's Crew", "Dołącz do ekipy znajomego", "Únete al grupo de un amigo");
            Add("There's no Crew code to paste. Copy the code from your friend's message first.", "Nie ma kodu ekipy do wklejenia. Najpierw skopiuj kod z wiadomości od znajomego.", "No hay ningún código de grupo para pegar. Copia primero el código del mensaje de tu amigo.");
            Add("Your friends' Crews", "Ekipy twoich znajomych", "Grupos de tus amigos");
            Add("No server needed: your Crew is shared with the people you play online.", "Bez serwera: twoja ekipa jest widoczna dla osób, z którymi grasz online.", "Sin servidor: tu grupo se comparte con las personas con las que juegas en línea.");
            Add("Crew code: {0}", "Kod ekipy: {0}", "Código del grupo: {0}");
            Add("Share", "Udostępnij", "Compartir");
            Add("Join my Shedhead Crew \"{0}\"! Open Progress > Crew and enter the code {1}", "Dołącz do mojej ekipy w Shedhead „{0}”! Otwórz Postępy > Ekipa i wpisz kod {1}", "¡Únete a mi grupo de Shedhead \"{0}\"! Abre Progreso > Grupo e introduce el código {1}");
            Add("Join my Crew", "Dołącz do mojej ekipy", "Únete a mi grupo");
            Add("Sure? Tap again", "Na pewno? Dotknij ponownie", "¿Seguro? Toca otra vez");
            Add("Crew points", "Punkty ekipy", "Puntos del grupo");
            Add("Crew goal", "Cel ekipy", "Objetivo del grupo");
            Add("games together: {0} free spins", "wspólne gry: {0} darmowe obroty", "partidas juntos: {0} giros gratis");
            Add("Crew streak", "Seria ekipy", "Racha del grupo");
            Add("{0} day", "{0} dzień", "{0} día");
            Add("{0} days", "{0} dni", "{0} días");
            Add("playing together", "wspólnej gry", "jugando juntos");
            Add("Crew battles", "Bitwy ekip", "Batallas de grupos");
            Add("won this week", "wygrane w tym tygodniu", "ganadas esta semana");
            Add("Play online with your Crew: +{0}% coins and XP with one Crewmate, +{1}% with two or more.", "Graj online ze swoją ekipą: +{0}% monet i XP z jedną osobą z ekipy, +{1}% z dwiema lub więcej.", "Juega en línea con tu grupo: +{0}% de monedas y XP con un compañero, +{1}% con dos o más.");
            Add("Crewmates", "Członkowie ekipy", "Compañeros de grupo");
            Add("No Crewmates yet. Share your code, then play an online game together and they'll appear here.", "Nie ma jeszcze nikogo w ekipie. Udostępnij kod i zagrajcie razem online, a pojawią się tutaj.", "Aún no tienes compañeros. Comparte tu código y jugad una partida en línea juntos: aparecerán aquí.");
            Add("Crew leaderboard this week", "Ranking ekip w tym tygodniu", "Clasificación de grupos esta semana");
            Add("Crewmates' points update whenever you play together.", "Punkty członków ekipy aktualizują się, gdy gracie razem.", "Los puntos de tus compañeros se actualizan cada vez que jugáis juntos.");
            Add("{0} member", "{0} członek", "{0} miembro");
            Add("{0} members", "członkowie: {0}", "{0} miembros");
            Add("This week's leaderboard", "Ranking tego tygodnia", "Clasificación de esta semana");
            Add("1st place 10 points, escaping (not last) 5, playing 1. New week in {0}d {1}h.",
                "1. miejsce 10 pkt, ucieczka (nie ostatni) 5, gra 1. Nowy tydzień za {0} d {1} h.",
                "1.er puesto 10 puntos, escapar (no último) 5, jugar 1. Nueva semana en {0} d {1} h.");
            Add("(you)", "(ty)", "(tú)");
            Add("{0} pts", "{0} pkt", "{0} pts");
            Add("Remove", "Usuń", "Quitar");
            Add("+{0} weekly points ({1} this week)", "+{0} pkt tygodniowych ({1} w tym tygodniu)", "+{0} puntos semanales ({1} esta semana)");
            Add("Play an online game and the people you play with appear here, with their level, frame and points.",
                "Zagraj online, a osoby, z którymi grasz, pojawią się tutaj z poziomem, ramką i punktami.",
                "Juega en línea y las personas con las que juegues aparecerán aquí, con su nivel, marco y puntos.");
            Add("Friends' points update whenever you play together. Everyone you play online is added.",
                "Punkty znajomych aktualizują się, gdy gracie razem. Każdy, z kim grasz online, jest dodawany.",
                "Los puntos de tus amigos se actualizan cuando jugáis juntos. Se añade a todos con quienes juegas en línea.");
            Add("Friends' points update whenever you play together. Everyone you play with a join code is added. Tap the star to make someone a favourite: favourites stay on your list.",
                "Punkty znajomych aktualizują się, gdy gracie razem. Każdy, z kim grasz przez kod, jest dodawany. Dotknij gwiazdki, aby dodać kogoś do ulubionych: ulubieni zostają na liście.",
                "Los puntos de tus amigos se actualizan cuando jugáis juntos. Se añade a todos con quienes juegas con un código. Toca la estrella para marcar a alguien como favorito: los favoritos se quedan en tu lista.");
            Add("Show everyone", "Pokaż wszystkich", "Mostrar a todos");
            // player cards
            Add("{0} of {1} items collected", "Zebrane przedmioty: {0} z {1}", "{0} de {1} objetos conseguidos");
            Add("Showing off", "Na pokaz", "Para presumir");
            Add("Wearing now", "Teraz używa", "Lleva puesto");
            Add("Showcase", "Gablota", "Vitrina");
            Add("Pick up to four favourites. Friends see them after your next online game together.", "Wybierz do czterech ulubionych. Znajomi zobaczą je po waszej następnej wspólnej grze online.", "Elige hasta cuatro favoritos. Tus amigos los verán tras vuestra próxima partida en línea.");
            Add("Nothing to show yet. Play another online game together to see their items.", "Na razie nic tu nie ma. Zagrajcie razem online jeszcze raz, aby zobaczyć te przedmioty.", "Todavía no hay nada. Jugad otra partida en línea para ver sus objetos.");
            Add("Tap an item to see it bigger.", "Dotknij przedmiotu, aby go powiększyć.", "Toca un objeto para verlo más grande.");
            Add("Choose items", "Wybierz przedmioty", "Elegir objetos");
            Add("Show off", "Pochwal się", "Presumir");
            Add("Stop showing", "Nie pokazuj", "Dejar de mostrar");
            Add("Your player card shows {0} of {1} items.", "Twoja karta gracza pokazuje przedmioty: {0} z {1}.", "Tu tarjeta de jugador muestra {0} de {1} objetos.");
            Add("Tap an item's picture, then Show off, to put it on your player card.", "Dotknij obrazka przedmiotu, a potem Pochwal się, aby dodać go do karty gracza.", "Toca la imagen de un objeto y luego Presumir para ponerlo en tu tarjeta de jugador.");
            Add("Tap anyone to see their player card and the items they're showing off.", "Dotknij gracza, aby zobaczyć jego kartę i przedmioty, którymi się chwali.", "Toca a cualquiera para ver su tarjeta y los objetos de los que presume.");
            Add("Show favourites ({0})", "Pokaż ulubionych ({0})", "Mostrar favoritos ({0})");
            Add("You and the host have different versions of Shedhead. Update the game on both phones.",
                "Ty i host macie różne wersje Shedhead. Zaktualizuj grę na obu telefonach.",
                "Tú y el anfitrión tenéis versiones distintas de Shedhead. Actualiza el juego en ambos teléfonos.");
            Add("HIGH / LOW", "WYŻEJ / NIŻEJ", "MAYOR / MENOR"); // under the 7 when choosing an Ace's value
            Add("SKIP", "POMINIĘCIE", "¡SALTO!");
            Add("SKIP x{0}", "POMINIĘCIE x{0}", "¡SALTO x{0}!");
            Add("REVERSE", "ZMIANA KIERUNKU", "CAMBIO DE SENTIDO");
            Add("DOUBLE REVERSE", "PODWÓJNA ZMIANA", "DOBLE CAMBIO");
            Add("RESET", "RESET", "REINICIO");
            Add("HIGHER than 7", "WYŻEJ niż 7", "MAYOR que 7");
            Add("LOWER than 7", "NIŻEJ niż 7", "MENOR que 7");
            Add("ACE = {0}", "AS = {0}", "AS = {0}");
            Add("YOUR TURN", "TWOJA TURA", "TU TURNO");
            Add("TIME'S UP!", "KONIEC CZASU!", "¡SE ACABÓ EL TIEMPO!");
            Add("You ran out of time", "Skończył ci się czas", "Se te acabó el tiempo");
            Add("{0} ran out of time", "{0}: koniec czasu", "A {0} se le acabó el tiempo");
            Add("JACK", "WALET", "JOTA");
            Add("QUEEN", "DAMA", "REINA");
            Add("KING", "KRÓL", "REY");
            Add("ACE", "AS", "AS");
            Add("You pick up 1 card", "Bierzesz 1 kartę", "Recoges 1 carta");
            Add("You pick up {0} cards", "Bierzesz karty: {0}", "Recoges {0} cartas");
            Add("{0} picks up 1 card", "{0} bierze 1 kartę", "{0} recoge 1 carta");
            Add("{0} picks up {1} cards", "{0} bierze karty: {1}", "{0} recoge {1} cartas");
            // Pick up any time
            Add("You choose to pick up 1 card", "Postanawiasz wziąć 1 kartę", "Decides recoger 1 carta");
            Add("You choose to pick up {0} cards", "Postanawiasz wziąć karty: {0}", "Decides recoger {0} cartas");
            Add("{0} chooses to pick up 1 card", "{0} postanawia wziąć 1 kartę", "{0} decide recoger 1 carta");
            Add("{0} chooses to pick up {1} cards", "{0} postanawia wziąć karty: {1}", "{0} decide recoger {1} cartas");
            Add("Pick up pile", "Weź stos", "Recoger montón");
            Add("Tap again", "Dotknij ponownie", "Toca otra vez");
            Add("Pick up the pile instead of playing? Tap again.", "Wziąć stos zamiast grać? Dotknij ponownie.", "¿Recoger el montón en vez de jugar? Toca otra vez.");
            Add("Pick up any time", "Bierz stos kiedy chcesz", "Recoger cuando quieras");
            Add("pick up any time", "branie stosu kiedy chcesz", "recoger cuando quieras");
            Add("BURN THE PILE", "SPAL STOS", "QUEMAR EL MONTÓN");
            Add("Ace counts as a 10", "As liczy się jako 10", "El As cuenta como un 10");
            Add("Or count your Ace as...", "Albo policz Asa jako...", "O cuenta tu As como...");
            Add("Or count your Ace as... (LOWER than 7 was called)", "Albo policz Asa jako... (wybrano NIŻEJ niż 7)", "O cuenta tu As como... (se pidió MENOR que 7)");
            Add("ACE BURN!", "AS PALI!", "¡EL AS QUEMA!");
            Add("{0}. Take a moment...", "{0}. Chwila na zastanowienie...", "{0}. Tómate un momento...");
            Add("You're the Shedhead!", "Jesteś Shedheadem!", "¡Eres el Shedhead!");
            Add("You finish {0}!", "Kończysz na miejscu {0}!", "¡Terminas en {0} lugar!");
            Add("{0} is the Shedhead!", "{0} jest Shedheadem!", "¡{0} es el Shedhead!");
            Add("{0} finishes {1}!", "{0} kończy na miejscu {1}!", "¡{0} termina en {1} lugar!");

            // pile viewer + results
            Add("The pile is empty", "Stos jest pusty", "El montón está vacío");
            Add("The pile: 1 card", "Stos: 1 karta", "El montón: 1 carta");
            Add("The pile: {0} cards", "Stos: kart {0}", "El montón: {0} cartas");
            Add("Burned so far: {0}     Left in deck: {1}", "Spalone: {0}     W talii: {1}", "Quemadas: {0}     Quedan en el mazo: {1}");
            Add("Top card: {0}", "Na wierzchu: {0}", "Carta de arriba: {0}");
            Add("(counts as {0})", "(liczy się jako {0})", "(vale {0})");
            Add("Next card must be {0}", "Następna karta: {0}", "La siguiente debe ser {0}");
            Add("In the pile:", "W stosie:", "En el montón:");
            Add("Close", "Zamknij", "Cerrar");
            Add("Play again", "Odtwórz ponownie", "Ver de nuevo");
            Add("Animations are off in Settings, so this can't play.", "Animacje są wyłączone w Ustawieniach, więc nie można tego odtworzyć.", "Las animaciones están desactivadas en Ajustes, así que no se puede reproducir.");
            Add("You win!", "Wygrywasz!", "¡Has ganado!");
            Add("{0} wins!", "{0} wygrywa!", "¡{0} gana!");
            Add("{0} players", "Graczy: {0}", "{0} jugadores");
            Add("+{0} coins  (you have {1})", "+{0} monet  (masz {1})", "+{0} monedas  (tienes {1})");
            Add("Shedhead!", "Shedhead!", "¡Shedhead!");
            Add("Play Again", "Zagraj ponownie", "Jugar otra vez");
            Add("Waiting for the host...", "Czekanie na gospodarza...", "Esperando al anfitrión...");

            // rules engine messages
            Add("any card", "dowolną kartę", "cualquier carta");
            Add("{0} or higher", "{0} lub wyżej", "{0} o más");
            Add("Needs {0} or higher", "Potrzeba {0} lub wyżej", "Necesitas {0} o más");
            Add("Must be HIGHER than 7", "Musi być WYŻEJ niż 7", "Debe ser MAYOR que 7");
            Add("Must be LOWER than 7", "Musi być NIŻEJ niż 7", "Debe ser MENOR que 7");
            Add("Waiting for a choice to be made", "Czekanie na wybór", "Esperando una elección");
            Add("It isn't your turn", "To nie Twoja tura", "No es tu turno");
            Add("Face-down cards are turned over one at a time", "Zakryte karty odkrywa się po jednej", "Las cartas boca abajo se giran de una en una");
            Add("Select a card first", "Najpierw wybierz kartę", "Elige una carta primero");
            Add("Play the cards in your hand first", "Najpierw zagraj karty z ręki", "Primero juega las cartas de tu mano");
            Add("You have no face-up cards left", "Nie masz już odkrytych kart", "No te quedan cartas boca arriba");
            Add("That card isn't available", "Ta karta jest niedostępna", "Esa carta no está disponible");
            Add("Multiple cards must all be the same rank", "Kilka kart musi mieć tę samą wartość", "Varias cartas deben tener el mismo valor");
            Add("Play your other cards first", "Najpierw zagraj pozostałe karty", "Primero juega tus otras cartas");
            Add("No card there", "Tu nie ma karty", "Ahí no hay carta");
            Add("There is nothing to pick up", "Nie ma czego brać", "No hay nada que recoger");
            Add("Turn over a face-down card", "Odkryj zakrytą kartę", "Gira una carta boca abajo");
            Add("You have a card you can play", "Masz kartę, którą możesz zagrać", "Tienes una carta que puedes jugar");
            Add("No 7 to call", "Nie ma siódemki do ogłoszenia", "No hay ningún 7 que cantar");
            Add("Choose HIGHER or LOWER", "Wybierz WYŻEJ lub NIŻEJ", "Elige MAYOR o MENOR");
            Add("No Ace choice to make", "Nie ma wyboru Asa", "No hay que elegir el As");
            Add("The Ace can't burn right now", "As nie może teraz spalić stosu", "El As no puede quemar ahora");
            Add("The Ace can be: {0}", "As może być: {0}", "El As puede ser: {0}");
            Add("Face-down cards come last", "Zakryte karty gra się na końcu", "Las cartas boca abajo van al final");

            // computer skill + guided game
            Add("Computer skill", "Poziom komputera", "Nivel del ordenador");
            Add("Easy", "Łatwy", "Fácil");
            Add("Hard", "Trudny", "Difícil");
            Add("Easy: relaxed computers that often waste their best cards.", "Łatwy: wyluzowani przeciwnicy, którzy często marnują najlepsze karty.", "Fácil: rivales tranquilos que a menudo malgastan sus mejores cartas.");
            Add("Normal: computers that play sensibly.", "Normalny: przeciwnicy grający rozsądnie.", "Normal: rivales que juegan con sentido.");
            Add("Hard: computers that save their best cards and target whoever is winning.", "Trudny: przeciwnicy oszczędzają najlepsze karty i celują w tego, kto wygrywa.", "Difícil: rivales que guardan sus mejores cartas y van a por quien va ganando.");
            Add("Guided game", "Gra z poradnikiem", "Partida guiada");
            Add("Play the guided game", "Zagraj z poradnikiem", "Jugar la partida guiada");
            Add("New to Shedhead?", "Pierwszy raz w Shedhead?", "¿Nuevo en Shedhead?");
            Add("Play a short guided game first. It explains every special card the moment it comes up.", "Zagraj najpierw krótką grę z poradnikiem. Wyjaśnia każdą kartę specjalną, gdy tylko się pojawi.", "Juega primero una partida guiada corta. Explica cada carta especial en cuanto aparece.");
            Add("Teach me", "Naucz mnie", "Enséñame");
            Add("I know how to play", "Umiem grać", "Ya sé jugar");
            Add("Guided game complete!", "Gra z poradnikiem ukończona!", "¡Partida guiada completada!");
            Add("Tip {0}", "Wskazówka {0}", "Consejo {0}");
            Add("Quick guide", "Szybki przewodnik", "Guía rápida");
            Add("Full rules", "Pełne zasady", "Reglas completas");
            Add("Help", "Pomoc", "Ayuda");
            Add("Hint", "Podpowiedź", "Pista");
            Add("Tip", "Wskazówka", "Consejo");
            Add("Just play", "Po prostu gram", "Jugar ya");
            Add("Beginner help", "Pomoc dla nowych", "Ayuda inicial");
            Add("Beginner help: On", "Pomoc dla nowych: Wł.", "Ayuda inicial: Sí");
            Add("Beginner help: Off", "Pomoc dla nowych: Wył.", "Ayuda inicial: No");
            Add("The guided game teaches you as you play, and it's the easiest way to start. Or jump straight in: short tips will pop up, and you can press Help or Hint any time.", "Gra z poradnikiem uczy w trakcie gry i to najłatwiejszy początek. Możesz też od razu zagrać: pojawią się krótkie wskazówki, a w każdej chwili możesz nacisnąć Pomoc lub Podpowiedź.", "La partida guiada te enseña mientras juegas y es la forma más fácil de empezar. O juega ya: verás consejos cortos y puedes pulsar Ayuda o Pista cuando quieras.");
            Add("Get rid of all your cards. The last player holding cards is the Shedhead!", "Pozbądź się wszystkich kart. Kto ostatni zostanie z kartami, jest Shedheadem!", "Quédate sin cartas. ¡El último con cartas es el Shedhead!");
            Add("Play a card the same as or higher than the top card. Can't? Pick up the pile.", "Zagraj kartę równą lub wyższą niż karta na wierzchu. Nie możesz? Weź stos.", "Juega una carta igual o mayor que la de arriba. ¿No puedes? Recoge el montón.");
            Add("Play your hand first, then your face-up cards, then your face-down cards.", "Najpierw graj z ręki, potem odkryte karty, a na końcu zakryte.", "Primero juega tu mano, luego las cartas boca arriba y al final las boca abajo.");
            Add("Reset", "Reset", "Reinicio");
            Add("Higher or lower", "Wyżej czy niżej", "Mayor o menor");
            Add("Burn", "Spalenie", "Quemar");
            Add("Reverse", "Zmiana kierunku", "Cambio de sentido");
            Add("You choose", "Ty wybierasz", "Tú eliges");
            Add("Four the same", "Cztery takie same", "Cuatro iguales");
            Add("Goes on almost anything. The next player can play any card.", "Pasuje prawie na wszystko. Następny gracz może zagrać dowolną kartę.", "Va sobre casi todo. El siguiente jugador puede jugar cualquier carta.");
            Add("Goes on almost anything. It copies the card under it.", "Pasuje prawie na wszystko. Kopiuje kartę pod spodem.", "Va sobre casi todo. Copia la carta de debajo.");
            Add("You choose: the next card must be higher or lower than 7.", "Ty wybierasz: następna karta musi być wyższa albo niższa niż 7.", "Tú eliges: la siguiente carta debe ser mayor o menor que 7.");
            Add("The next player misses a turn.", "Następny gracz traci kolejkę.", "El siguiente jugador pierde su turno.");
            Add("Throws the whole pile away, and you go again.", "Wyrzuca cały stos, a ty grasz jeszcze raz.", "Tira todo el montón y vuelves a jugar.");
            Add("Play goes round the other way.", "Gra toczy się w drugą stronę.", "El juego gira en sentido contrario.");
            Add("The best card. Pick which number it counts as.", "Najlepsza karta. Wybierz, jaką ma wartość.", "La mejor carta. Elige qué número vale.");
            Add("Four of one number in a row burns the pile too.", "Cztery takie same pod rząd też palą stos.", "Cuatro del mismo número seguidas también queman el montón.");
            Add("Switched off in this game.", "Wyłączone w tej grze.", "Desactivado en esta partida.");
            // Card quiz, daily tip, quick guide after skipping the lesson
            Add("Playing", "Gra", "Partida");
            Add("Card quiz", "Quiz o kartach", "Test de cartas");
            Add("Card quiz: win {0} coins!", "Quiz: wygraj {0} monet!", "Test: ¡gana {0} monedas!");
            Add("What does this card do?", "Co robi ta karta?", "¿Qué hace esta carta?");
            Add("What happens when four the same are played in a row?", "Co się dzieje, gdy zagrane zostaną cztery takie same pod rząd?", "¿Qué pasa cuando se juegan cuatro iguales seguidas?");
            Add("Get all {0} right to win {1} coins!", "Odpowiedz dobrze na wszystkie {0}, a wygrasz {1} monet!", "¡Acierta las {0} y gana {1} monedas!");
            Add("Just for fun: you've already won the coins.", "Dla zabawy: monety już masz.", "Por diversión: ya ganaste las monedas.");
            Add("Right!", "Dobrze!", "¡Correcto!");
            Add("Not quite!", "Nie tym razem!", "¡Casi!");
            Add("Next", "Dalej", "Siguiente");
            Add("See how you did", "Zobacz wynik", "Ver resultado");
            Add("You know them all!", "Znasz je wszystkie!", "¡Te las sabes todas!");
            Add("Nearly there!", "Już prawie!", "¡Ya casi!");
            Add("You got {0} of {1} right.", "Dobre odpowiedzi: {0} z {1}.", "Has acertado {0} de {1}.");
            Add("You've already won the coins, but well played!", "Monety już masz, ale brawo!", "Ya ganaste las monedas, ¡pero bien jugado!");
            Add("These are the ones to learn:", "Tych jeszcze się naucz:", "Estas son las que te faltan:");
            Add("Try again", "Spróbuj ponownie", "Otra vez");
            Add("The whole game in 20 seconds", "Cała gra w 20 sekund", "Todo el juego en 20 segundos");
            Add("Play now", "Graj teraz", "Jugar ya");
            Add("Daily tip", "Rada dnia", "Consejo del día");
            Add("Save your 10s for a big pile. A 10 burns it and you go again.", "Zachowaj 10 na duży stos. 10 go spala i grasz jeszcze raz.", "Guarda tus 10 para un montón grande. El 10 lo quema y vuelves a jugar.");
            Add("A 2 goes on almost anything, so keep one for when you're stuck.", "2 pasuje prawie na wszystko, więc zachowaj jedną na trudną chwilę.", "El 2 va sobre casi todo: guarda uno para cuando te atasques.");
            Add("Play two or three of the same number together to empty your hand faster.", "Zagrywaj naraz dwie lub trzy takie same karty, by szybciej opróżnić rękę.", "Juega dos o tres del mismo número a la vez para vaciar antes la mano.");
            Add("Four of one number in a row burns the pile. Watch for a chance to finish the set!", "Cztery takie same pod rząd palą stos. Wypatruj okazji, by dołożyć czwartą!", "Cuatro del mismo número seguidas queman el montón. ¡Busca la ocasión de completarlas!");
            Add("An 8 skips the next player. With only two players, you go again.", "8 pomija następnego gracza. Gdy gracie we dwoje, grasz jeszcze raz.", "El 8 salta al siguiente jugador. Si solo sois dos, vuelves a jugar.");
            Add("A 3 copies the card under it: on an 8 it skips, on a Queen it turns play around.", "3 kopiuje kartę pod spodem: na 8 pomija gracza, na Damie odwraca kierunek.", "El 3 copia la carta de debajo: sobre un 8 salta, sobre una Reina cambia el sentido.");
            Add("An Ace can be almost any number. It's your best card, so don't waste it early.", "As może być prawie każdą kartą. To twoja najlepsza karta, nie zużyj jej za wcześnie.", "El As puede ser casi cualquier número. Es tu mejor carta: no la gastes pronto.");
            Add("Swapping before play? Put your strongest cards face up. You'll need them at the end.", "Zamiana przed grą? Połóż najmocniejsze karty odkryte. Przydadzą się na końcu.", "¿Cambias antes de jugar? Pon tus mejores cartas boca arriba. Las necesitarás al final.");
            Add("After a 7, you choose: the next card must be higher or lower than 7.", "Po zagraniu 7 ty wybierasz: następna karta ma być wyższa albo niższa niż 7.", "Con un 7 eliges tú: la siguiente carta debe ser mayor o menor que 7.");
            Add("Someone nearly out? A Queen or an 8 can stop them getting their turn.", "Ktoś już prawie kończy? Dama albo 8 może zabrać mu kolejkę.", "¿A alguien le queda poco? Una Reina o un 8 puede quitarle el turno.");
            Add("Picking up isn't always bad: a pile with 10s and Aces in it can win you the game.", "Branie stosu nie zawsze jest złe: stos z 10 i Asami może dać ci wygraną.", "Recoger no siempre es malo: un montón con 10 y Ases puede darte la partida.");
            Add("Play your low cards first and keep the special ones for later.", "Najpierw zagrywaj niskie karty, a specjalne zachowaj na później.", "Juega primero tus cartas bajas y guarda las especiales para después.");
            Add("Tap the pile in a game to see every card in it.", "Dotknij stosu podczas gry, by zobaczyć wszystkie jego karty.", "Toca el montón durante la partida para ver todas sus cartas.");
            Add("Not sure what a card does? Press Help in any game.", "Nie wiesz, co robi karta? Naciśnij Pomoc w dowolnej grze.", "¿No sabes qué hace una carta? Pulsa Ayuda en cualquier partida.");
            Add("RESET", "RESET", "REINICIO");
            Add("COPY", "KOPIA", "COPIA");
            Add("HIGH / LOW", "WYŻEJ / NIŻEJ", "MAYOR / MENOR");
            Add("SKIP", "POMIJA", "SALTO");
            Add("BURN", "PALI", "QUEMA");
            Add("REVERSE", "ODWRACA", "INVIERTE");
            Add("YOU CHOOSE", "WYBIERASZ", "ELIGES");
            Add("Stuck? Press Hint and the game shows you a good card to play. Press Help to see what every special card does.", "Nie wiesz, co zagrać? Naciśnij Podpowiedź, a gra pokaże dobrą kartę. Naciśnij Pomoc, by zobaczyć, co robi każda karta specjalna.", "¿Atascado? Pulsa Pista y el juego te muestra una buena carta. Pulsa Ayuda para ver qué hace cada carta especial.");
            Add("Try the {0}: {1}", "Spróbuj {0}: {1}", "Prueba el {0}: {1}");
            Add("it resets the pile", "resetuje stos", "reinicia el montón");
            Add("it copies the card under it", "kopiuje kartę pod spodem", "copia la carta de debajo");
            Add("you pick higher or lower", "wybierasz wyżej lub niżej", "eliges mayor o menor");
            Add("the next player misses a turn", "następny gracz traci kolejkę", "el siguiente pierde su turno");
            Add("it burns the pile and you go again", "pali stos i grasz znowu", "quema el montón y repites");
            Add("it turns play around", "odwraca kierunek gry", "cambia el sentido");
            Add("it can be what you need", "może być tym, czego potrzebujesz", "puede ser lo que necesites");
            Add("more cards gone in one go", "pozbywasz się kilku kart naraz", "te quitas varias de golpe");
            Add("your lowest card that fits", "twoja najniższa pasująca karta", "tu carta más baja que encaja");
            Add("a good one to lose now", "dobrze się jej teraz pozbyć", "buena para soltar ahora");
            Add("Nothing fits. Tap a face-up card to take it with the pile.", "Nic nie pasuje. Dotknij odkrytej karty, by wziąć ją ze stosem.", "Nada encaja. Toca una carta boca arriba para llevártela con el montón.");
            Add("Nothing fits. Press PICK UP PILE.", "Nic nie pasuje. Weź stos.", "Nada encaja. Recoge el montón.");
            Add("Tap any face-down card. It's pure luck!", "Dotknij dowolnej zakrytej karty. To czysty traf!", "Toca cualquier carta boca abajo. ¡Es pura suerte!");
            Add("Press END TURN.", "Zakończ turę.", "Termina el turno.");
            Add("Press TAKE THE SKIP.", "Przyjmij pominięcie.", "Acepta el salto.");
            Add("Press HIGHER.", "Wybierz WYŻEJ.", "Elige MAYOR.");
            Add("Press LOWER.", "Wybierz NIŻEJ.", "Elige MENOR.");
            Add("Press BURN THE PILE.", "Spal stos.", "Quema el montón.");
            Add("Choose {0}.", "Wybierz {0}.", "Elige {0}.");
            Add("Quickdraw", "Szybki strzał", "Desenfunde rápido");
            Add("BULLSEYE!", "W DZIESIĄTKĘ!", "¡DIANA!");
            Add("MELTED!", "STOPIONE!", "¡DERRETIDO!");
            Add("ZAPPED!", "PORAŻONE!", "¡FULMINADO!");
            Add("JACKPOT!", "JACKPOT!", "¡PREMIO GORDO!");
            Add("BLACK HOLE!", "CZARNA DZIURA!", "¡AGUJERO NEGRO!");
            Add("POP!", "PUK!", "¡PUM!");
            Add("GOTCHA!", "MAM CIĘ!", "¡TE PILLÉ!");
            Add("CHOMP!", "CHAPS!", "¡ÑAM!");
            Add("Got it", "Jasne", "Entendido");
            Add("Skip tips", "Pomiń wskazówki", "Saltar consejos");
            Add("Welcome to Shedhead! Try to get rid of all your cards. The last player left holding cards is the Shedhead.",
                "Witaj w Shedhead! Postaraj się pozbyć wszystkich kart. Ostatni gracz, któremu zostaną karty, jest Shedheadem.",
                "¡Bienvenido a Shedhead! Intenta quedarte sin cartas. El último jugador al que le queden cartas es el Shedhead.");
            Add("You have 3 cards in your hand, 3 face-up cards on the table, and 3 face-down cards underneath them. Play your hand first, then your face-up cards. Your face-down cards come last, and you don't get to look at them first.",
                "Masz 3 karty w ręce, 3 odkryte karty na stole i 3 zakryte karty pod nimi. Najpierw zagraj karty z ręki, potem odkryte. Zakryte karty są na końcu i nie możesz ich wcześniej zobaczyć.",
                "Tienes 3 cartas en la mano, 3 cartas boca arriba en la mesa y 3 cartas boca abajo debajo de ellas. Juega primero las de la mano y luego las de boca arriba. Las de boca abajo van al final, y no puedes mirarlas antes.");
            Add("Your turn! Play a card that's the same as or higher than the top card on the pile. Drag it onto the pile, or tap it and press PLAY. Cards you can't play look darker.",
                "Twoja tura! Zagraj kartę taką samą lub wyższą niż górna karta na stosie. Przeciągnij ją na stos albo dotknij jej i naciśnij ZAGRAJ. Karty, których nie możesz zagrać, są ciemniejsze.",
                "¡Tu turno! Juega una carta igual o más alta que la carta de arriba del montón. Arrástrala al montón, o tócala y pulsa JUGAR. Las cartas que no puedes jugar se ven más oscuras.");
            Add("You have more than one card with the same number. Tap them all, then press PLAY, to get rid of them in one go.",
                "Masz więcej niż jedną kartę z tą samą liczbą. Dotknij ich wszystkich i naciśnij ZAGRAJ, żeby pozbyć się ich za jednym razem.",
                "Tienes más de una carta con el mismo número. Tócalas todas y pulsa JUGAR para quitártelas de una vez.");
            Add("After your turn, you take cards from the deck until you have 3 in your hand again (as long as the deck has cards left).",
                "Po swojej turze dobierasz karty z talii, aż znów będziesz mieć 3 w ręce (dopóki w talii są karty).",
                "Después de tu turno, robas cartas del mazo hasta volver a tener 3 en la mano (mientras queden cartas en el mazo).");
            Add("A 2 resets the pile. It can go on anything, and the next player can play any card on top of it.",
                "2 resetuje stos. Można ją położyć na wszystko, a następny gracz może na nią zagrać dowolną kartę.",
                "Un 2 reinicia el montón. Se puede poner sobre cualquier carta, y el siguiente jugador puede jugar la carta que quiera encima.");
            Add("When you play a 7, you choose HIGHER or LOWER. The next player must then play a card higher than 7, or lower than 7.",
                "Gdy zagrasz 7, wybierasz WYŻEJ lub NIŻEJ. Następny gracz musi wtedy zagrać kartę wyższą niż 7 albo niższą niż 7.",
                "Cuando juegas un 7, eliges MAYOR o MENOR. El siguiente jugador debe jugar una carta más alta que 7, o más baja que 7.");
            Add("A 3 copies the card underneath it. Put a 3 on an 8 and it skips like an 8; put it on a Queen and it reverses. You can also add 3s to a set: 9, 9 and 3 count as three 9s. A 3 goes on anything, except after HIGHER on a 7.",
                "3 kopiuje kartę pod sobą. Połóż 3 na 8, a pominie gracza jak 8; połóż ją na Damie, a zmieni kierunek. Możesz też dołożyć 3 do zestawu: 9, 9 i 3 liczą się jak trzy 9. 3 można położyć na wszystko, oprócz sytuacji po WYŻEJ na 7.",
                "Un 3 copia la carta que tiene debajo. Pon un 3 sobre un 8 y salta como un 8; ponlo sobre una Reina y cambia el sentido. También puedes añadir 3 a un grupo: 9, 9 y 3 cuentan como tres 9. Un 3 va sobre cualquier carta, salvo después de MAYOR en un 7.");
            Add("You can keep going! Play another card with the same number: one you just drew, one of your face-up cards, or turn over a face-down card. A 3 or an Ace counts as a match too. If a face-down card doesn't match, it goes into your hand. When you're done, press END TURN. Once you're down to your face-down cards, though, there's no END TURN: you must keep turning them over until one doesn't match.",
                "Możesz grać dalej! Zagraj kolejną kartę z tą samą liczbą: właśnie dobraną, jedną z odkrytych kart albo odkryj kartę zakrytą. 3 lub As też pasują. Jeśli zakryta karta nie pasuje, trafia do twojej ręki. Gdy skończysz, naciśnij KONIEC TURY. Ale gdy zostały ci już tylko zakryte karty, nie ma KONIEC TURY: musisz je odkrywać, aż któraś nie będzie pasować.",
                "¡Puedes seguir! Juega otra carta con el mismo número: una que acabes de robar, una de tus cartas boca arriba, o gira una carta boca abajo. Un 3 o un As también valen. Si una carta boca abajo no coincide, va a tu mano. Cuando termines, pulsa TERMINAR TURNO. Pero cuando solo te quedan cartas boca abajo, no hay TERMINAR TURNO: debes seguir girándolas hasta que una no coincida.");
            Add("An 8 makes the next player miss their turn. Play two 8s together and the next two players miss a turn. With only two players left, an 8 means you go again.",
                "8 sprawia, że następny gracz traci turę. Zagraj dwie 8 naraz, a dwóch kolejnych graczy straci turę. Gdy zostało tylko dwóch graczy, 8 oznacza, że grasz jeszcze raz.",
                "Un 8 hace que el siguiente jugador pierda su turno. Juega dos 8 juntos y los dos siguientes jugadores pierden su turno. Si solo quedan dos jugadores, un 8 significa que vuelves a jugar.");
            Add("A 10 burns the pile: those cards are out of the game, and whoever played the 10 goes again. A 10 can go on anything, except after LOWER on a 7.",
                "10 spala stos: te karty wypadają z gry, a kto zagrał 10, gra jeszcze raz. 10 można położyć na wszystko, oprócz sytuacji po NIŻEJ na 7.",
                "Un 10 quema el montón: esas cartas salen del juego, y quien jugó el 10 vuelve a jugar. Un 10 va sobre cualquier carta, salvo después de MENOR en un 7.");
            Add("A Queen changes the direction of play. The arrows around the table show which way it's going.",
                "Dama zmienia kierunek gry. Strzałki wokół stołu pokazują, w którą stronę idzie gra.",
                "La Reina cambia el sentido del juego. Las flechas alrededor de la mesa muestran hacia dónde va.");
            Add("An Ace is the highest card, and you choose what it counts as: any number the same as or higher than the top card. It gets that card's power too! Or choose 10 to burn the pile.",
                "As to najwyższa karta i to ty wybierasz, jako co się liczy: dowolna liczba równa lub wyższa od górnej karty. Ma też moc tej karty! Albo wybierz 10, by spalić stos.",
                "El As es la carta más alta y tú eliges qué vale: cualquier número igual o mayor que la carta de arriba. ¡También tiene el poder de esa carta! O elige 10 para quemar el montón.");
            Add("None of your cards can go on the pile, so you have to pick up the whole pile. Press PICK UP PILE. Don't worry, it happens to everyone!",
                "Żadna z twoich kart nie pasuje na stos, więc musisz zabrać cały stos. Naciśnij WEŹ STOS. Spokojnie, to zdarza się każdemu!",
                "Ninguna de tus cartas se puede poner en el montón, así que tienes que recoger todo el montón. Pulsa RECOGER MONTÓN. ¡Tranquilo, le pasa a todo el mundo!");
            Add("Your hand is empty and the deck has run out, so now you play your face-up cards. The rules are the same as before.",
                "Twoja ręka jest pusta, a talia się skończyła, więc teraz grasz odkrytymi kartami. Zasady są takie same jak wcześniej.",
                "Tu mano está vacía y el mazo se ha acabado, así que ahora juegas tus cartas boca arriba. Las reglas son las mismas que antes.");
            Add("Last stage! Tap one of your face-down cards to turn it over. If it can't go on the pile, you pick up the pile and that card.",
                "Ostatni etap! Dotknij jednej z zakrytych kart, aby ją odwrócić. Jeśli nie pasuje na stos, zabierasz stos razem z tą kartą.",
                "¡Última fase! Toca una de tus cartas boca abajo para darle la vuelta. Si no se puede poner en el montón, recoges el montón y esa carta.");
            Add("Tip: tap the pile (or View pile) to see every card in it and plan your next move.",
                "Wskazówka: dotknij stosu (lub Pokaż stos), aby zobaczyć wszystkie jego karty i zaplanować ruch.",
                "Consejo: toca el montón (o Ver montón) para ver todas sus cartas y planear tu jugada.");
            Add("Someone has played all their cards and is out! The game carries on until only one player is left holding cards.",
                "Ktoś zagrał wszystkie karty i kończy grę! Gra toczy się dalej, aż tylko jednemu graczowi zostaną karty.",
                "¡Alguien ha jugado todas sus cartas y ha terminado! La partida sigue hasta que solo a un jugador le queden cartas.");

            // progress: levels, banners, results
            Add("Progress", "Postępy", "Progreso");
            Add("Daily", "Dzienne", "Diarios");
            Add("Achievements", "Osiągnięcia", "Logros");
            Add("Stats", "Statystyki", "Estadísticas");
            Add("Level {0}", "Poziom {0}", "Nivel {0}");
            Add("Level {0}!", "Poziom {0}!", "¡Nivel {0}!");
            Add("+{0} XP", "+{0} PD", "+{0} XP");
            Add("{0} / {1} XP", "{0} / {1} PD", "{0} / {1} XP");
            Add("Achievement unlocked!", "Odblokowano osiągnięcie!", "¡Logro desbloqueado!");
            Add("Daily challenge complete!", "Wyzwanie dnia ukończone!", "¡Reto diario completado!");
            Add("All 3 daily challenges done!", "Wszystkie 3 wyzwania dnia ukończone!", "¡Los 3 retos diarios completados!");
            Add("All daily challenges done. New ones tomorrow!", "Wszystkie wyzwania dnia ukończone. Nowe jutro!", "Retos diarios completados. ¡Mañana hay nuevos!");
            Add("1 daily challenge left today", "Zostało 1 wyzwanie na dziś", "Te queda 1 reto diario hoy");
            Add("{0} daily challenges left today", "Wyzwania na dziś do zrobienia: {0}", "Retos diarios pendientes hoy: {0}");
            Add("Day streak: {0}", "Seria dni: {0}", "Racha de días: {0}");
            Add("Done!", "Zrobione!", "¡Hecho!");
            Add("Unlocked", "Odblokowane", "Desbloqueado");
            Add("{0} of {1} unlocked", "Odblokowano {0} z {1}", "{0} de {1} desbloqueados");
            Add("Daily bonus collected. Come back tomorrow for new challenges!", "Dzienny bonus odebrany. Wróć jutro po nowe wyzwania!", "Bonus diario conseguido. ¡Vuelve mañana para nuevos retos!");
            Add("Finish all 3 for a bonus: +{0} coins and +{1} XP", "Ukończ wszystkie 3, a dostaniesz bonus: +{0} monet i +{1} PD", "Completa los 3 para un bonus: +{0} monedas y +{1} XP");
            Add("New challenges in {0}h {1}m", "Nowe wyzwania za {0} godz. {1} min", "Nuevos retos en {0} h {1} min");
            Add("Daily reward", "Dzienna nagroda", "Recompensa diaria");
            Add("Daily rewards", "Dzienne nagrody", "Recompensas diarias");
            Add("CLAIM", "ODBIERZ", "RECOGER");
            Add("Day {0}", "Dzień {0}", "Día {0}");
            Add("Spin", "Obrót", "Giro");
            Add("{0} + spin", "{0} + obrót", "{0} + giro");
            Add("Free spin", "Darmowy obrót", "Giro gratis");
            Add("+1 free spin!", "+1 darmowy obrót!", "¡+1 giro gratis!");
            Add("{0} coins + a free spin", "{0} monet + darmowy obrót", "{0} monedas + un giro gratis");
            Add("Welcome back! Here's today's reward.", "Witaj ponownie! Oto dzisiejsza nagroda.", "¡Bienvenido de nuevo! Aquí tienes la recompensa de hoy.");
            Add("Day {0} in a row! Here's today's reward.", "Dzień {0} z rzędu! Oto dzisiejsza nagroda.", "¡{0} días seguidos! Aquí tienes la recompensa de hoy.");
            Add("Today's reward is collected.", "Dzisiejsza nagroda odebrana.", "La recompensa de hoy ya está recogida.");
            Add("Come back tomorrow for: {0}", "Wróć jutro po: {0}", "Vuelve mañana para conseguir: {0}");
            Add("Week {0} of your streak: Day 7 prize {1} coins", "Tydzień {0} twojej serii: nagroda dnia 7 to {1} monet", "Semana {0} de tu racha: premio del día 7, {1} monedas");
            Add("(next week: {0})", "(w przyszłym tygodniu: {0})", "(la semana que viene: {0})");
            Add("The Day 7 prize grows every week you keep going, up to {0} coins. Miss a day and it starts again from Day 1.",
                "Nagroda dnia 7 rośnie z każdym tygodniem serii, aż do {0} monet. Opuść dzień, a zaczniesz od dnia 1.",
                "El premio del día 7 crece cada semana que sigues, hasta {0} monedas. Si fallas un día, vuelves al día 1.");
            Add("Play every day to reach Day 7. Miss a day and it starts again from Day 1.",
                "Graj codziennie, aby dojść do dnia 7. Opuść dzień, a zaczniesz od dnia 1.",
                "Juega cada día para llegar al día 7. Si te saltas un día, vuelves al día 1.");
            Add("Keep your streak going! Day {0} reward: {1}.", "Nie przerywaj serii! Nagroda za dzień {0}: {1}.", "¡Sigue la racha! Recompensa del día {0}: {1}.");
            Add("Play every day for bigger daily rewards. Tomorrow: {0}.", "Graj codziennie po większe nagrody. Jutro: {0}.", "Juega cada día para mejores recompensas. Mañana: {0}.");
            Add("Collect", "Odbierz", "Recoger");

            // daily challenges
            Add("Play 3 games", "Zagraj 3 gry", "Juega 3 partidas");
            Add("Play 5 games", "Zagraj 5 gier", "Juega 5 partidas");
            Add("Burn the pile 5 times", "Spal stos 5 razy", "Quema el montón 5 veces");
            Add("Play 2 or more cards together, 4 times", "Zagraj 2 lub więcej kart naraz, 4 razy", "Juega 2 o más cartas juntas, 4 veces");
            Add("Be one of the first half of players to finish, twice (like 1st or 2nd of 4)",
                "Skończ w pierwszej połowie graczy, 2 razy (np. 1. lub 2. z 4)",
                "Termina en la primera mitad de los jugadores, 2 veces (como 1.º o 2.º de 4)");
            Add("Call HIGHER or LOWER with a 7, 3 times", "Wybierz WYŻEJ lub NIŻEJ siódemką, 3 razy", "Elige MAYOR o MENOR con un 7, 3 veces");
            Add("Play a game with 5 or more players to the end", "Dokończ grę z 5 lub więcej graczami", "Juega hasta el final una partida con 5 o más jugadores");
            Add("Win a game against Hard computers", "Wygraj z trudnymi przeciwnikami", "Gana una partida contra rivales difíciles");
            Add("Play 30 cards", "Zagraj 30 kart", "Juega 30 cartas");
            Add("Reset the pile with a 2, 3 times", "Zresetuj stos dwójką, 3 razy", "Reinicia el montón con un 2, 3 veces");
            Add("Burn the pile with a 10, twice", "Spal stos dziesiątką, 2 razy", "Quema el montón con un 10, 2 veces");
            Add("Burn the pile with four of a kind", "Spal stos czterema takimi samymi kartami", "Quema el montón con cuatro iguales");
            Add("Copy the card below with a 3, 3 times", "Skopiuj kartę pod spodem trójką, 3 razy", "Copia la carta de debajo con un 3, 3 veces");
            Add("Play 3 of your face-down cards", "Zagraj 3 zakryte karty", "Juega 3 de tus cartas boca abajo");
            Add("Skip 2 players at once with two 8s", "Pomiń 2 graczy naraz dwiema ósemkami", "Salta a 2 jugadores a la vez con dos 8");
            Add("Spin the prize wheel", "Zakręć kołem nagród", "Gira la ruleta de premios");
            Add("Win a game against Normal or Hard computers (or friends)", "Wygraj z normalnymi lub trudnymi przeciwnikami (albo ze znajomymi)", "Gana contra rivales normales o difíciles (o amigos)");
            Add("Win a game", "Wygraj grę", "Gana una partida");
            Add("Win 2 games", "Wygraj 2 gry", "Gana 2 partidas");
            Add("Burn the pile 3 times", "Spal stos 3 razy", "Quema el montón 3 veces");
            Add("Skip 3 players with 8s", "Pomiń 3 graczy ósemkami", "Salta a 3 jugadores con ochos");
            Add("Reverse play twice with a Queen", "Zmień kierunek gry Damą 2 razy", "Invierte el sentido con una Reina 2 veces");
            Add("Finish a game without picking up the pile", "Skończ grę bez brania stosu", "Termina una partida sin recoger el montón");
            Add("Burn the pile with an Ace", "Spal stos Asem", "Quema el montón con un As");
            Add("Play 5 special cards (2, 7, 8, 10, Q or A)", "Zagraj 5 kart specjalnych (2, 7, 8, 10, D lub A)", "Juega 5 cartas especiales (2, 7, 8, 10, R o A)");

            // achievements
            Add("Class Dismissed", "Lekcja zaliczona", "Clase terminada");
            Add("Finish the guided game.", "Ukończ grę z poradnikiem.", "Termina la partida guiada.");
            Add("Winner Winner", "Zwycięzca", "Ganador, ganador");
            Add("Win your first game.", "Wygraj pierwszą grę.", "Gana tu primera partida.");
            Add("Card Shark", "Karciany rekin", "Tiburón de las cartas");
            Add("Win 10 games.", "Wygraj 10 gier.", "Gana 10 partidas.");
            Add("Top Dog", "Szef stołu", "El jefe");
            Add("Win 50 games.", "Wygraj 50 gier.", "Gana 50 partidas.");
            Add("Regular", "Stały bywalec", "Habitual");
            Add("Play 10 games.", "Zagraj 10 gier.", "Juega 10 partidas.");
            Add("Pub Legend", "Legenda pubu", "Leyenda del bar");
            Add("Play 50 games.", "Zagraj 50 gier.", "Juega 50 partidas.");
            Add("Lifer", "Weteran", "Veterano");
            Add("Play 200 games.", "Zagraj 200 gier.", "Juega 200 partidas.");
            Add("Pyromaniac", "Piroman", "Pirómano");
            Add("Burn the pile 25 times.", "Spal stos 25 razy.", "Quema el montón 25 veces.");
            Add("Inferno", "Inferno", "Infierno");
            Add("Burn the pile 100 times.", "Spal stos 100 razy.", "Quema el montón 100 veces.");
            Add("On Fire", "W ogniu", "En racha");
            Add("Win 3 games in a row.", "Wygraj 3 gry z rzędu.", "Gana 3 partidas seguidas.");
            Add("Unstoppable", "Nie do zatrzymania", "Imparable");
            Add("Win 5 games in a row.", "Wygraj 5 gier z rzędu.", "Gana 5 partidas seguidas.");
            Add("Crowd Pleaser", "Ulubieniec tłumu", "El favorito del público");
            Add("Win a game with 6 or more players.", "Wygraj grę z 6 lub więcej graczami.", "Gana una partida con 6 o más jugadores.");
            Add("Full House", "Pełny stół", "Mesa llena");
            Add("Win a 10-player game.", "Wygraj grę z 10 graczami.", "Gana una partida de 10 jugadores.");
            Add("Giant Slayer", "Pogromca gigantów", "Matagigantes");
            Add("Win against Hard computers.", "Wygraj z trudnymi przeciwnikami.", "Gana a los rivales difíciles.");
            Add("Boss Level", "Poziom boss", "Nivel jefe");
            Add("Win 10 games against Hard computers.", "Wygraj 10 gier z trudnymi przeciwnikami.", "Gana 10 partidas a los rivales difíciles.");
            Add("Untouchable", "Nietykalny", "Intocable");
            Add("Win without picking up the pile once.", "Wygraj, ani razu nie biorąc stosu.", "Gana sin recoger el montón ni una vez.");
            Add("Comeback Kid", "Mistrz powrotów", "Rey de la remontada");
            Add("Win after picking up 10 or more cards at once.", "Wygraj po wzięciu naraz 10 lub więcej kart.", "Gana después de recoger 10 o más cartas de golpe.");
            Add("Hoarder", "Zbieracz", "Acaparador");
            Add("Pick up 15 or more cards at once.", "Weź naraz 15 lub więcej kart.", "Recoge 15 o más cartas de golpe.");
            Add("Skip Day", "Dzień wolny", "Día libre");
            Add("Skip 3 players with one play.", "Pomiń 3 graczy jednym ruchem.", "Salta a 3 jugadores en una jugada.");
            Add("Four of a Kind", "Kareta", "Póker");
            Add("Play four cards of the same rank at once.", "Zagraj naraz cztery karty tej samej wartości.", "Juega cuatro cartas del mismo valor a la vez.");
            Add("Social Butterfly", "Dusza towarzystwa", "Alma de la fiesta");
            Add("Finish a multiplayer game.", "Ukończ grę wieloosobową.", "Termina una partida multijugador.");
            Add("Party Animal", "Imprezowicz", "Fiestero");
            Add("Finish 10 multiplayer games.", "Ukończ 10 gier wieloosobowych.", "Termina 10 partidas multijugador.");
            Add("Wear the Crown", "Korona dla Ciebie", "Lleva la corona");
            Add("Be the Shedhead for the first time.", "Zostań Shedheadem po raz pierwszy.", "Sé el Shedhead por primera vez.");
            Add("Daily Grind", "Codzienna harówka", "Rutina diaria");
            Add("Complete 10 daily challenges.", "Ukończ 10 wyzwań dnia.", "Completa 10 retos diarios.");
            Add("Week Streak", "Tydzień z rzędu", "Semana seguida");
            Add("Play 7 days in a row.", "Graj 7 dni z rzędu.", "Juega 7 días seguidos.");
            Add("Double Digits", "Dwucyfrowy", "Doble dígito");
            Add("Reach level 10.", "Osiągnij poziom 10.", "Llega al nivel 10.");
            Add("Card Thrower", "Rzucacz kart", "Lanzacartas");
            Add("Play 1,000 cards.", "Zagraj 1000 kart.", "Juega 1000 cartas.");

            // stats
            Add("Games played", "Rozegrane gry", "Partidas jugadas");
            Add("Wins", "Wygrane", "Victorias");
            Add("Win rate", "Odsetek wygranych", "Porcentaje de victorias");
            Add("Times you were the Shedhead", "Ile razy byłeś Shedheadem", "Veces que fuiste el Shedhead");
            // The fun stats
            Add("Escaped", "Ucieczki", "Escapadas");
            Add("Crowned Shedhead", "Korona Shedheada", "Coronado Shedhead");
            Add("Piles torched", "Spalone stosy", "Montones quemados");
            Add("1st places", "1. miejsca", "1.os puestos");
            Add("The results", "Wyniki", "Resultados");
            Add("Games dealt in", "Rozegrane gry", "Partidas jugadas");
            Add("Time played", "Czas gry", "Tiempo jugado");
            Add("Escape rate (not last)", "Ucieczki (nie ostatni)", "Escapadas (no último)");
            Add("Longest run without the crown", "Najdłuższa seria bez korony", "Racha más larga sin corona");
            Add("Current run without the crown", "Obecna seria bez korony", "Racha actual sin corona");
            Add("Top-half finishes", "Miejsca w górnej połowie", "Puestos en la mitad superior");
            Add("Games with friends online", "Gry ze znajomymi online", "Partidas con amigos en línea");
            Add("Fire!", "Ogień!", "¡Fuego!");
            Add("Burned with a 10", "Spalone dziesiątką", "Quemados con un 10");
            Add("Burned with an Ace", "Spalone asem", "Quemados con un As");
            Add("Four-of-a-kind bonfires", "Ogniska z czwórek", "Hogueras de cuatro iguales");
            Add("Biggest bonfire (cards)", "Największe ognisko (karty)", "Mayor hoguera (cartas)");
            Add("Chaos", "Chaos", "Caos");
            Add("Players you skipped", "Pominięci gracze", "Jugadores saltados");
            Add("Times you got skipped", "Ile razy cię pominięto", "Veces que te saltaron");
            Add("Queens that flipped the table", "Damy, które odwróciły stół", "Reinas que dieron la vuelta");
            Add("Fresh starts with a 2", "Nowe starty dwójką", "Reinicios con un 2");
            Add("Copycat 3s played", "Zagrane trójki-kopie", "Treses copiones jugados");
            Add("HIGHER or LOWER calls", "Wybory WYŻEJ lub NIŻEJ", "Cantos MAYOR o MENOR");
            Add("The pile", "Stos", "El montón");
            Add("Cards hoovered up", "Zgarnięte karty", "Cartas recogidas");
            Add("Biggest haul (cards)", "Największy łup (karty)", "Mayor botín (cartas)");
            Add("Tactical pick-ups", "Taktyczne wzięcia stosu", "Recogidas tácticas");
            Add("Face-down gambles", "Ryzyko z zakrytymi", "Apuestas boca abajo");
            Add("Cards slapped down", "Rzucone karty", "Cartas jugadas");
            Add("Social", "Towarzysko", "Social");
            Add("Reactions sent", "Wysłane reakcje", "Reacciones enviadas");
            Add("You've hoovered up {0} cards. That's about {1} whole decks!", "Zgarnąłeś już {0} kart. To około {1} całych talii!", "Has recogido {0} cartas. ¡Son unas {1} barajas enteras!");
            Add("{0} piles torched. The fire brigade knows your name.", "{0} spalonych stosów. Straż pożarna zna cię po imieniu.", "{0} montones quemados. Los bomberos ya saben tu nombre.");
            Add("You've skipped {0} players. They remember.", "Pominąłeś {0} graczy. Oni pamiętają.", "Has saltado a {0} jugadores. Lo recuerdan.");
            Add("You've been skipped {0} times. Rude.", "Pominięto cię {0} razy. Niegrzecznie.", "Te han saltado {0} veces. Qué maleducados.");
            Add("You've worn the Shedhead crown {0} times. It suits you.", "Nosiłeś koronę Shedheada {0} razy. Pasuje ci.", "Has llevado la corona de Shedhead {0} veces. Te queda bien.");
            Add("Your best run: {0} games in a row without the crown.", "Twoja najlepsza seria: {0} gier z rzędu bez korony.", "Tu mejor racha: {0} partidas seguidas sin corona.");
            Add("{0} Queens played. Round and round we go.", "Zagrane damy: {0}. Kręcimy się w kółko.", "{0} Reinas jugadas. Vueltas y más vueltas.");
            Add("Your biggest haul was {0} cards. Ouch.", "Twój największy łup to {0} kart. Auć.", "Tu mayor botín fue de {0} cartas. Ay.");
            Add("{0} reactions sent. The table's chattiest player.", "Wysłane reakcje: {0}. Najgadatliwszy gracz przy stole.", "{0} reacciones enviadas. El más charlatán de la mesa.");
            Add("Play a few games and your fun facts will appear here.", "Zagraj kilka gier, a tu pojawią się ciekawostki.", "Juega unas partidas y aquí aparecerán tus curiosidades.");
            Add("Escape Artist", "Mistrz ucieczek", "Escapista");
            Add("Avoid being the Shedhead 5 games in a row.", "Unikaj bycia Shedheadem 5 gier z rzędu.", "Evita ser el Shedhead 5 partidas seguidas.");
            Add("Mastermind", "Strateg", "Cerebro");
            Add("Pick up the pile by choice 10 times.", "Weź stos z wyboru 10 razy.", "Recoge el montón por elección 10 veces.");
            Add("Bonfire Night", "Noc ognisk", "Noche de hogueras");
            Add("Burn a pile of 15 or more cards.", "Spal stos z 15 lub więcej kart.", "Quema un montón de 15 cartas o más.");
            Add("Current win streak", "Obecna seria wygranych", "Racha de victorias actual");
            Add("Best win streak", "Najlepsza seria wygranych", "Mejor racha de victorias");
            Add("Wins against Hard computers", "Wygrane z trudnymi przeciwnikami", "Victorias contra rivales difíciles");
            Add("Multiplayer games", "Gry wieloosobowe", "Partidas multijugador");
            Add("Cards played", "Zagrane karty", "Cartas jugadas");
            Add("Piles burned", "Spalone stosy", "Montones quemados");
            Add("Times you picked up", "Ile razy brałeś stos", "Veces que recogiste");
            Add("Biggest pick-up", "Największy wzięty stos", "Mayor montón recogido");
            Add("Players skipped", "Pominięci gracze", "Jugadores saltados");
            Add("Daily challenges done", "Ukończone wyzwania dnia", "Retos diarios completados");
            Add("Best day streak", "Najdłuższa seria dni", "Mejor racha de días");

            // quick reactions
            Add("React", "Reaguj", "Reaccionar");
            Add("Reactions", "Reakcje", "Reacciones");
            Add("Nice one!", "Niezłe!", "¡Buena esa!");
            Add("Well played!", "Dobrze zagrane!", "¡Bien jugado!");
            Add("Unlucky!", "Pech!", "¡Mala suerte!");
            Add("Ouch, sorry!", "Auć, sorki!", "¡Uy, perdona!");
            Add("Good game!", "Dobra gra!", "¡Buena partida!");
            Add("So close!", "Było blisko!", "¡Casi!");
            Add("Big brain move!", "Ale mózg!", "¡Jugada de genio!");
            Add("You're on fire!", "Ale jesteś w formie!", "¡Estás que lo petas!");
            Add("Not the pile!", "Tylko nie stos!", "¡El montón no!");
            Add("Respect!", "Szacun!", "¡Respeto!");
            Add("Hehe, oops!", "Hehe, ups!", "¡Jeje, ups!");
            Add("My turn to shine!", "Teraz moja kolej!", "¡Ahora me toca brillar!");
            Add("What a save!", "Ale obrona!", "¡Menuda salvada!");
            Add("Nice shot!", "Niezły strzał!", "¡Buen tiro!");
            Add("Secret found! New picture: {0}", "Znaleziono sekret! Nowy obrazek: {0}", "¡Secreto encontrado! Nueva imagen: {0}");
            Add("Secret picture found!", "Znaleziono tajny obrazek!", "¡Imagen secreta encontrada!");
            Add("Secrets found: {0} of {1}", "Znalezione sekrety: {0} z {1}", "Secretos encontrados: {0} de {1}");
            Add("The title is hiding something", "Tytuł coś ukrywa", "El título esconde algo");
            Add("Someone gets loud near the finish", "Ktoś hałasuje tuż przed metą", "Alguien hace ruido cerca de la meta");
            Add("VROOOOM! Nobody stops the van!", "BRUUUM! Nikt nie zatrzyma vana!", "¡BRUUUM! ¡Nadie para la furgoneta!");
            Add("Someone hates being poked", "Ktoś nie lubi szturchania", "Alguien odia que lo toquen");
            Add("Golden Goose", "Złota Gęś", "Ganso de Oro");
            Add("Complete every achievement", "Zdobądź wszystkie osiągnięcia", "Completa todos los logros");
            Add("SOMETHING HAS OPENED ITS EYES", "COŚ OTWORZYŁO OCZY", "ALGO HA ABIERTO LOS OJOS");
            Add("Complete every achievement and something will open its eyes.", "Zdobądź wszystkie osiągnięcia, a coś otworzy oczy.", "Completa todos los logros y algo abrirá los ojos.");
            Add("Something is watching you from the main menu.", "Coś obserwuje cię z menu głównego.", "Algo te observa desde el menú principal.");
            Add("There is no table here…", "Tu nie ma stołu…", "Aquí no hay mesa…");
            Add("YOU HAVE BEEN SEEN", "WIDZĄ CIĘ", "TE HAN VISTO");
            Add("Made this game. Has already seen how it ends.", "Twórca tej gry. Już zna zakończenie.", "Creó este juego. Ya ha visto el final.");
            Add("You and everyone else against SShedhead. Get rid of your cards first to win.", "Ty i wszyscy inni przeciwko SShedhead. Pozbądź się kart wcześniej, by wygrać.", "Tú y todos los demás contra SShedhead. Quédate sin cartas antes para ganar.");
            Add("SShedhead defeated!", "SShedhead pokonany!", "¡SShedhead ha caído!");
            Add("You beat SShedhead!", "Pokonujesz SShedhead!", "¡Has vencido a SShedhead!");
            Add("SShedhead saw it coming", "SShedhead to przewidział", "SShedhead lo vio venir");
            Add("Golden Van", "Złoty Van", "Furgoneta de Oro");
            foreach (var c in Characters.All) foreach (var (en, pl, es) in c.Lines) Add(en, pl, es); // what the computer characters say
            Add("Lucky escape!", "Ale się udało!", "¡Por los pelos!");
            Add("Plot twist!", "Zwrot akcji!", "¡Giro inesperado!");
            Add("Not again!", "Znowu?!", "¡Otra vez no!");
            Add("Sneaky!", "Sprytnie!", "¡Qué astuto!");
            Add("Here we go!", "No to jazda!", "¡Allá vamos!");
            Add("Oh no you don't!", "O nie, nie!", "¡Ni hablar!");
            Add("Saved by the 10!", "Dziesiątka ratuje!", "¡Salvado por el 10!");
            Add("Pile party!", "Impreza na stosie!", "¡Fiesta de cartas!");
            // Friends leaderboard: rivalries
            Add("Last week's champion: {0} ({1} pts)", "Mistrz zeszłego tygodnia: {0} ({1} pkt)", "Campeón de la semana pasada: {0} ({1} pts)");
            Add("Previous champion: {0} ({1} pts)", "Poprzedni mistrz: {0} ({1} pkt)", "Campeón anterior: {0} ({1} pts)");
            Add("you!", "ty!", "¡tú!");
            Add("{0} win", "{0} wygrana", "{0} victoria");
            Add("{0} wins", "Wygrane: {0}", "{0} victorias");
            Add("{0} Shedhead", "{0} raz Shedhead", "{0} vez Shedhead");
            Add("{0} Shedheads", "Shedhead: {0} razy", "{0} veces Shedhead");
            Add("this week", "w tym tygodniu", "esta semana");
            Add("not played together yet", "jeszcze nie graliście razem", "aún no habéis jugado juntos");
            Add("you {0}-{1} them", "ty {0}-{1} oni", "tú {0}-{1} ellos");
            Add("you've won {0} in a row", "wygrałeś {0} z rzędu", "has ganado {0} seguidas");
            Add("they've won {0} in a row", "wygrali {0} z rzędu", "han ganado {0} seguidas");
            Add("You're level with {0}. Next game decides it!", "Remis z {0}. Następna gra rozstrzygnie!", "Empatado con {0}. ¡La próxima partida decide!");
            Add("You're {0} pts behind {1}. Catch them!", "Tracisz {0} pkt do {1}. Dogoń!", "Vas {0} pts por detrás de {1}. ¡Alcánzale!");
            Add("You lead {0} by {1} pts. Hold on!", "Prowadzisz przed {0} o {1} pkt. Trzymaj się!", "Le sacas {1} pts a {0}. ¡Aguanta!");
            Add("4 colours: diamonds are blue and clubs are green, so every suit stands out. Reactions Off hides everyone's quick reactions. Card log: a list of every card played this game (tap Log at the side of the table).",
                "4 kolory: karo są niebieskie, a trefle zielone, więc każdy kolor się wyróżnia. Reakcje wyłączone ukrywają szybkie reakcje wszystkich graczy. Dziennik kart: lista wszystkich zagranych kart (dotknij Log z boku stołu).",
                "4 colores: los diamantes son azules y los tréboles verdes, así cada palo destaca. Con Reacciones en No se ocultan las reacciones rápidas de todos. Registro de cartas: una lista de todas las cartas jugadas (toca Log al lado de la mesa).");

            // swap before play
            Add("Swap before play", "Zamiana przed grą", "Intercambio antes de jugar");
            Add("READY", "GOTOWE", "LISTO");
            Add("Swap cards: tap a hand card, then a face-up card. Press READY when you're happy.",
                "Zamień karty: dotknij karty w ręce, a potem odkrytej karty. Naciśnij GOTOWE, gdy skończysz.",
                "Cambia cartas: toca una carta de la mano y luego una boca arriba. Pulsa LISTO cuando quieras.");
            Add("Now tap a face-up card to swap with it", "Teraz dotknij odkrytej karty, aby ją zamienić", "Ahora toca una carta boca arriba para cambiarla");
            Add("Now tap a card in your hand to swap with it", "Teraz dotknij karty w ręce, aby ją zamienić", "Ahora toca una carta de tu mano para cambiarla");
            Add("Waiting for 1 player to be ready...", "Czekamy, aż 1 gracz będzie gotowy...", "Esperando a que 1 jugador esté listo...");
            Add("Waiting for {0} players to be ready...", "Czekamy na gotowość graczy: {0}...", "Esperando a que {0} jugadores estén listos...");
            Add("{0} is ready", "{0} jest gotowy", "{0} está listo");
            Add("Swapping is over", "Zamiana się skończyła", "El intercambio ha terminado");

            Add("Card, table and sound art is generated in code for this game.", "Grafika kart, stołów i dźwięki są generowane w kodzie tej gry.", "El arte de cartas y mesas y los sonidos se generan por código para este juego.");
            Add("Classic court cards: Byron Knoll (public domain)", "Klasyczne figury: Byron Knoll (domena publiczna)", "Figuras clásicas: Byron Knoll (dominio público)");
            Add("Card faces", "Wygląd kart", "Caras de las cartas");
            Add("LAST CARD", "OSTATNIA KARTA", "ÚLTIMA CARTA");
            Add("YOU", "TY", "TÚ");
            Add("WIN!", "WYGRYWASZ!", "¡GANAS!");
            Add("WINS!", "WYGRYWA!", "¡GANA!");
            Add("YOU'RE THE", "JESTEŚ", "ERES EL");
            Add("{0} IS THE", "{0} JEST", "{0} ES EL");
            Add("SHEDHEAD!", "SHEDHEAD!", "¡SHEDHEAD!");
            Add("Text & card size", "Rozmiar tekstu i kart", "Tamaño de texto y cartas");
            Add("Simple", "Prosty", "Sencillo");

            // the story intro
            Add("Skip", "Pomiń", "Saltar");
            Add("Our story", "Nasza historia", "Nuestra historia");
            Add("Back in college, my friends pulled out a battered deck of cards between lessons.",
                "W college, między lekcjami, moi przyjaciele wyciągnęli zniszczoną talię kart.",
                "En la universidad, entre clase y clase, mis amigos sacaron una baraja muy gastada.");
            Add("They taught me a game: three cards face down, three face up, and one rule above all. Don't be the last one holding cards.",
                "Nauczyli mnie gry: trzy karty zakryte, trzy odkryte i jedna najważniejsza zasada. Nie zostań ostatni z kartami w ręce.",
                "Me enseñaron un juego: tres cartas boca abajo, tres boca arriba y una regla por encima de todo. No seas el último con cartas.");
            Add("We played it every break. Loud, silly and fiercely competitive.",
                "Graliśmy na każdej przerwie. Głośno, wesoło i z zaciętą rywalizacją.",
                "Jugábamos en cada descanso. Ruidosos, divertidos y muy competitivos.");
            Add("Those games became some of my favourite memories.",
                "Te partie stały się jednymi z moich ulubionych wspomnień.",
                "Esas partidas se convirtieron en algunos de mis mejores recuerdos.");
            Add("I will never forget them, and will always be grateful for those simpler times.",
                "Nigdy ich nie zapomnę i zawsze będę wdzięczny za te prostsze czasy.",
                "Nunca las olvidaré, y siempre estaré agradecido por aquellos tiempos más sencillos.");
            Add("So I made Shedhead, to keep that table going.",
                "Dlatego stworzyłem Shedhead, żeby tamten stół grał dalej.",
                "Por eso creé Shedhead, para que esa mesa siga en marcha.");
            Add("To my friends who dealt me in: thank you.",
                "Moim przyjaciołom, którzy wciągnęli mnie do gry: dziękuję.",
                "A mis amigos, que me dejaron entrar en la partida: gracias.");
            Add("I hope you have as much fun playing as we did back then.",
                "Mam nadzieję, że będziesz się bawić tak dobrze jak my wtedy.",
                "Espero que te diviertas tanto como nosotros entonces.");

            // game modes
            Add("Game mode", "Tryb gry", "Modo de juego");
            Add("Change", "Zmień", "Cambiar");
            Add("Done", "Gotowe", "Hecho");
            Add("Custom", "Własny", "Personalizado");
            Add("Big Battle", "Wielka bitwa", "Gran batalla");
            Add("Strategy", "Strategia", "Estrategia");
            Add("Chaos", "Chaos", "Caos");
            Add("Auto", "Auto", "Auto");
            Add("Decks", "Talie", "Barajas");
            Add("Cards in hand", "Karty w ręce", "Cartas en la mano");
            Add("Four of a kind burns", "Czwórka pali stos", "Cuatro iguales queman");
            Add("Frame", "Ramka", "Marco");
            // Card backs and banners drawn in code
            Add("Navy Stripes", "Granatowe paski", "Rayas marinas");
            Add("Red Checks", "Czerwona krata", "Cuadros rojos");
            Add("Chevron", "Jodełka", "Zigzag");
            Add("Argyle", "Romby", "Rombos");
            Add("Ocean Waves", "Fale oceanu", "Olas del mar");
            Add("Camo", "Moro", "Camuflaje");
            Add("Tartan", "Szkocka krata", "Tartán");
            Add("Honeycomb", "Plaster miodu", "Panal");
            Add("Thunder", "Burza", "Tormenta");
            Add("Starry Night", "Gwiaździsta noc", "Noche estrellada");
            Add("Tiger", "Tygrys", "Tigre");
            Add("Hot Flames", "Gorące płomienie", "Llamas");
            Add("Pink Hearts", "Różowe serca", "Corazones rosas");
            Add("Pastel Dots", "Pastelowe kropki", "Lunares pastel");
            Add("Mint Dots", "Miętowe kropki", "Lunares menta");
            Add("Lilac Stars", "Liliowe gwiazdki", "Estrellas lila");
            Add("Cloudy Sky", "Pochmurne niebo", "Cielo con nubes");
            Add("Flower Garden", "Ogród kwiatów", "Jardín de flores");
            Add("Paw Prints", "Ślady łapek", "Huellas");
            Add("Sprinkles", "Posypka", "Virutas de colores");
            Add("Butterflies", "Motyle", "Mariposas");
            Add("Pink Leopard", "Różowa pantera", "Leopardo rosa");
            Add("Rose Glitter", "Różowy brokat", "Purpurina rosa");
            Add("Golden Shimmer", "Złoty blask", "Brillo dorado");
            Add("Floating Hearts", "Unoszące się serca", "Corazones flotantes");
            Add("Rainbow Flow", "Płynąca tęcza", "Arcoíris en movimiento");
            Add("Disco Glitter", "Disco brokat", "Purpurina disco");
            Add("Twinkling Galaxy", "Migocząca galaktyka", "Galaxia brillante");
            Add("Blazing", "Ogień", "En llamas");
            Add("Pinstripe", "Prążki", "Raya diplomática");
            Add("Racing Stripes", "Pasy wyścigowe", "Franjas de carreras");
            Add("Waves", "Fale", "Olas");
            Add("Checkered Flag", "Flaga w szachownicę", "Bandera a cuadros");
            Add("Carbon", "Karbon", "Carbono");
            Add("Polka Dots", "Groszki", "Lunares");
            Add("Bubblegum", "Guma balonowa", "Chicle");
            Add("Cotton Clouds", "Bawełniane chmurki", "Nubes de algodón");
            Add("Lavender Flowers", "Lawendowe kwiaty", "Flores de lavanda");
            Add("Pastel Rainbow", "Pastelowa tęcza", "Arcoíris pastel");
            // Profile pictures (level rewards)
            Add("Paw", "Łapka", "Huella");
            Add("Bunny", "Króliczek", "Conejito");
            Add("Panda", "Panda", "Panda");
            Add("Teddy", "Miś", "Osito");
            Add("Flower", "Kwiatek", "Flor");
            Add("Butterfly", "Motyl", "Mariposa");
            Add("Cupcake", "Babeczka", "Magdalena");
            Add("Strawberry", "Truskawka", "Fresa");
            Add("Music", "Muzyka", "Música");
            Add("Football", "Piłka", "Fútbol");
            Add("Gamepad", "Pad", "Mando");
            Add("Rocket", "Rakieta", "Cohete");
            Add("Planet", "Planeta", "Planeta");
            Add("Gem", "Klejnot", "Gema");
            Add("Heart Eyes", "Zakochana buźka", "Ojos de corazón");
            Add("Cool Shades", "Okulary", "Gafas de sol");
            Add("Trophy", "Puchar", "Trofeo");
            Add("New picture: {0}!", "Nowe zdjęcie: {0}!", "¡Nueva foto: {0}!");
            Add("Mystery", "Niespodzianka", "Sorpresa");
            Add("Spin again", "Kręć jeszcze raz", "Gira otra vez");
            Add("Spin again!", "Kręć jeszcze raz!", "¡Gira otra vez!");
            Add("Coins", "Monety", "Monedas");
            Add("XP", "XP", "XP");
            Add("1 coin", "1 moneta", "1 moneda");
            Add("Lucky 777", "Szczęśliwe 777", "777 de la suerte");
            Add("Coin lottery", "Loteria monet", "Lotería de monedas");
            Add("Win dance", "Taniec zwycięstwa", "Baile de victoria");
            Add("2 spins", "2 obroty", "2 giros");
            Add("1 coin. Better luck next time!", "1 moneta. Następnym razem będzie lepiej!", "1 moneda. ¡Más suerte la próxima vez!");
            Add("Coin lottery: you won {0} coins!", "Loteria monet: wygrywasz {0} monet!", "Lotería de monedas: ¡ganas {0} monedas!");
            Add("{0} more spins!", "{0} dodatkowe obroty!", "¡{0} giros más!");
            Add("Coin lottery (1-500 coins)", "Loteria monet (1-500 monet)", "Lotería de monedas (1-500 monedas)");
            // The wheel's small words under each prize
            Add("coins", "monet", "monedas");
            Add("coin", "moneta", "moneda");
            Add("lucky coins", "szczęśliwych monet", "monedas de la suerte");
            Add("JACKPOT", "JACKPOT", "PREMIO GORDO");
            Add("Lottery", "Loteria", "Lotería");
            Add("1-500 coins", "1-500 monet", "1-500 monedas");
            Add("spin", "obrót", "giro");
            Add("spins", "obroty", "giros");
            Add("free item", "darmowy przedmiot", "objeto gratis");
            Add("{0} you don't own yet", "{0}, którego jeszcze nie masz", "{0} que aún no tienes");
            Add("Every spin gets a new wheel, picked at random. Chances on this wheel:",
                "Po każdym obrocie losowane jest nowe koło. Szanse na tym kole:",
                "Cada giro trae una rueda nueva, elegida al azar. Probabilidades en esta rueda:");
            Add("You own them all already, so +{0} coins!", "Masz już wszystkie, więc +{0} monet!", "Ya los tienes todos, así que ¡+{0} monedas!");
            Add("New {0}: {1}!", "Nowa rzecz ({0}): {1}!", "Nuevo ({0}): {1}!");
            Add("banner", "baner", "estandarte");
            Add("font", "czcionka", "fuente");
            Add("card back", "rewers", "reverso");
            Add("table", "stół", "mesa");
            Add("deck", "talia", "baraja");
            Add("frame", "ramka", "marco");
            Add("name style", "styl imienia", "estilo de nombre");
            Add("burn effect", "efekt spalenia", "efecto de quema");
            Add("win celebration", "świętowanie wygranej", "celebración de victoria");
            Add("No frame", "Bez ramki", "Sin marco");
            Add("Silver", "Srebro", "Plata");
            Add("Gold", "Złoto", "Oro");
            Add("Bronze", "Brąz", "Bronce");
            Add("Ruby", "Rubin", "Rubí");
            Add("Emerald", "Szmaragd", "Esmeralda");
            Add("Sapphire", "Szafir", "Zafiro");
            Add("Amethyst", "Ametyst", "Amatista");
            Add("Onyx", "Onyks", "Ónice");
            Add("Pearl", "Perła", "Perla");
            Add("Rose", "Róża", "Rosa");
            Add("Teal", "Morski", "Turquesa");
            Add("Amber", "Bursztyn", "Ámbar");
            Add("Double Silver", "Podwójne srebro", "Plata doble");
            Add("Double Gold", "Podwójne złoto", "Oro doble");
            Add("Gold Dots", "Złote kropki", "Puntos dorados");
            Add("Silver Dashes", "Srebrne kreski", "Rayas plateadas");
            Add("Sunset", "Zachód słońca", "Atardecer");
            Add("Ocean", "Ocean", "Océano");
            Add("Forest", "Las", "Bosque");
            Add("Royal Studs", "Królewskie ćwieki", "Tachuelas reales");
            Add("Laurel", "Laur", "Laurel");
            Add("Neon Pulse", "Neonowy puls", "Pulso neón");
            Add("Rainbow Spin", "Tęczowy wir", "Giro arcoíris");
            Add("Golden Sparkle", "Złoty blask", "Destello dorado");
            Add("Fire Ring", "Ognisty krąg", "Anillo de fuego");
            Add("Frost Shimmer", "Mroźny połysk", "Brillo helado");
            Add("Prize wheel", "Koło nagród", "Ruleta de premios");
            Add("SPIN", "KRĘĆ", "GIRAR");
            Add("Spin now!", "Zakręć teraz!", "¡Gira ahora!");
            Add("Free spin in {0}", "Darmowy obrót za {0}", "Giro gratis en {0}");
            Add("Next free spin in {0}.", "Następny darmowy obrót za {0}.", "Próximo giro gratis en {0}.");
            Add("You have 1 spin.", "Masz 1 obrót.", "Tienes 1 giro.");
            Add("You have {0} spins.", "Obroty: {0}.", "Tienes {0} giros.");
            Add("Free spin every {0} hours. Bonus spins: finish {1} games ({2}/{1}) or all 3 daily challenges.", "Darmowy obrót co {0} godz. Dodatkowe obroty: ukończ {1} gier ({2}/{1}) albo wszystkie 3 wyzwania dnia.", "Giro gratis cada {0} horas. Giros extra: termina {1} partidas ({2}/{1}) o los 3 retos diarios.");
            Add("A free spin every {0} hours, plus a bonus spin for every {1} games you finish and for finishing all 3 daily challenges (keep up to {2}). Spins are always free.", "Darmowy obrót co {0} godz. oraz dodatkowy obrót za każde {1} ukończonych gier i za wszystkie 3 wyzwania dnia (możesz zachować do {2}). Obroty są zawsze darmowe.", "Un giro gratis cada {0} horas, más un giro extra por cada {1} partidas que termines y por completar los 3 retos diarios (puedes guardar hasta {2}). Los giros son siempre gratis.");
            Add("Chances:", "Szanse:", "Probabilidades:");
            Add("JACKPOT! +{0} coins!", "JACKPOT! +{0} monet!", "¡PREMIO GORDO! ¡+{0} monedas!");
            Add("You won {0} coins!", "Wygrywasz {0} monet!", "¡Ganas {0} monedas!");
            Add("You won {0} XP!", "Wygrywasz {0} XP!", "¡Ganas {0} XP!");
            Add("less than a minute", "mniej niż minutę", "menos de un minuto");
            Add("{0}h {1}m", "{0} godz. {1} min", "{0} h {1} min");
            Add("{0} min", "{0} min", "{0} min");
            Add("Bonus spin earned!", "Zdobyto dodatkowy obrót!", "¡Giro extra conseguido!");
            Add("Spin the prize wheel on the main menu", "Zakręć kołem nagród w menu głównym", "Gira la ruleta de premios en el menú principal");
            Add("House rules", "Zasady domowe", "Reglas de la casa");
            Add("Tap a card power to switch it off or on (gold = on).", "Dotknij mocy karty, aby ją wyłączyć lub włączyć (złoty = wł.).", "Toca un poder de carta para desactivarlo o activarlo (dorado = activado).");
            Add("Card powers", "Moce kart", "Poderes de las cartas");
            Add(GameModePanel.PowersInfoText,
                "2: można ją położyć na wszystko (oprócz WYŻEJ niż 7) i resetuje stos.\n3: kopiuje kartę pod sobą razem z mocą (3 na 8 pomija). Nie można jej położyć na WYŻEJ niż 7.\n7: gracz wybiera WYŻEJ lub NIŻEJ dla następnego gracza.\n8: pomija następnego gracza. W grze 1 na 1 oznacza to, że grasz jeszcze raz. 8 można przekazać dalej: gdy 8 ma cię pominąć, zagraj własną 8 (lub asa jako 8), a pominięcia trafią na kolejnych graczy.\n10: można ją położyć na wszystko i pali stos; grasz jeszcze raz.\nDama: zmienia kierunek gry.\nAs: liczy się jako dowolna wybrana wartość (równa lub wyższa), razem z mocą tej karty, albo pali jak 10. Zagrany z innymi kartami liczy się jak one (W W A to trzy Walety).\nKareta: cztery karty tej samej wartości z rzędu palą stos.\nSerie: gdy skończy się ręka, kontynuuj odkrytymi kartami tej samej wartości; po ostatniej odkrytej (lub zakrytej) karcie odkryj kolejną. Ta sama wartość (lub 3) też się zagrywa; każda inna trafia do ręki (przy Asie lub 3 wybierasz: zagrać czy zachować).\nBierz stos kiedy chcesz: w swojej turze możesz wziąć stos zamiast grać, dopóki masz karty w ręce.\n\nWyłączona moc sprawia, że karta gra jak zwykła karta o swojej wartości.",
                "2: va sobre cualquier carta (salvo un 7 MAYOR) y reinicia el montón.\n3: copia la carta de debajo, con su poder (un 3 sobre un 8 salta). No puede ir sobre un 7 MAYOR.\n7: el jugador canta MAYOR o MENOR para el siguiente.\n8: salta al siguiente jugador. En un 1 contra 1 eso significa que vuelves a jugar. Los 8 se pueden pasar: si un 8 va a saltarte, juega uno tuyo (o un as como 8) y los saltos caen en los siguientes jugadores.\n10: va sobre cualquier carta y quema el montón; vuelves a jugar.\nReina: invierte el sentido del juego.\nAs: cuenta como el valor que elijas (igual o mayor), con el poder de esa carta, o quema como un 10. Jugado con otras cartas cuenta como ellas (J J A son tres Jotas).\nPóker: cuatro del mismo valor seguidas queman el montón.\nRachas: cuando se acaba tu mano, sigue con cartas boca arriba del mismo valor; tras tu última carta boca arriba (o una boca abajo), gira otra. El mismo valor (o un 3) también se juega; cualquier otra va a tu mano (con un As o un 3 tú eliges: jugarlo o guardarlo).\nRecoger cuando quieras: en tu turno puedes recoger el montón en vez de jugar, mientras tengas cartas en la mano.\n\nSi desactivas un poder, esa carta se juega como una carta normal de su valor.");
            Add("2 resets the pile", "2 resetuje stos", "El 2 reinicia el montón");
            Add("3 copies the card below", "3 kopiuje kartę pod spodem", "El 3 copia la carta de abajo");
            Add("7: higher or lower", "7: wyżej lub niżej", "7: mayor o menor");
            Add("8 skips a player", "8 pomija gracza", "El 8 salta a un jugador");
            Add("8 skips in a 1v1 too", "8 pomija też w 1 na 1", "El 8 salta también en 1 contra 1");
            Add("10 burns the pile", "10 pali stos", "El 10 quema el montón");
            Add("Queen reverses play", "Dama zmienia kierunek", "La Reina invierte el sentido");
            Add("Ace: pick its value", "As: wybierz wartość", "As: elige su valor");
            Add("Runs", "Serie", "Rachas");
            Add("2 reset", "reset 2", "reinicio del 2");
            Add("3 copy", "kopia 3", "copia del 3");
            Add("7 higher/lower", "7 wyżej/niżej", "7 mayor/menor");
            Add("8 skip", "pominięcie 8", "salto del 8");
            Add("8 skip in a 1v1", "pominięcie 8 w 1 na 1", "salto del 8 en 1 contra 1");
            Add("10 burn", "spalenie 10", "quema del 10");
            Add("Queen reverse", "zmiana kierunku Damą", "inversión de la Reina");
            Add("Ace choice", "wybór Asa", "elección del As");
            Add("four of a kind", "kareta", "póker");
            Add("runs", "serie", "rachas");
            Add("1 power off", "1 moc wyłączona", "1 poder desactivado");
            Add("{0} powers off", "Wyłączone moce: {0}", "{0} poderes desactivados");
            Add("All card powers on", "Wszystkie moce kart włączone", "Todos los poderes activados");
            Add("Off:", "Wyłączone:", "Desactivados:");
            Add("Classic rules", "Zasady klasyczne", "Reglas clásicas");
            Add("3 counts as {0}", "3 liczy się jako {0}", "El 3 cuenta como {0}");
            Add("END TURN", "KONIEC TURY", "TERMINAR TURNO");
            Add("{0} is keeping the run going...", "{0} kontynuuje serię...", "{0} sigue con la racha...");
            Add("Keep going? Turn over another face-down card (a {0}, a 3 or an Ace plays too), or END TURN", "Grasz dalej? Odkryj kolejną zakrytą kartę ({0}, 3 lub As też się zagrywa) albo KONIEC TURY", "¿Sigues? Gira otra carta boca abajo (un {0}, un 3 o un As también se juega) o TERMINAR TURNO");
            Add("You drew a {0}! Play it to keep the run going, or END TURN", "Dobrałeś {0}! Zagraj ją, by kontynuować serię, albo KONIEC TURY", "¡Has robado un {0}! Juégalo para seguir la racha o TERMINAR TURNO");
            Add("You drew a {0}! Play it too to keep the run going.", "Dobrałeś {0}! Zagraj ją też, by kontynuować serię.", "¡Has robado un {0}! Juégalo también para seguir la racha.");
            Add("You turned over a {0}!", "Odkryłeś {0}!", "¡Has dado la vuelta a un {0}!");
            Add("{0} turned over a {1}!", "{0} odkrywa {1}!", "¡{0} da la vuelta a un {1}!");
            Add("Your face-up cards can keep the run going! Tap them to play them too.", "Twoje odkryte karty mogą kontynuować serię! Dotknij ich, by je też zagrać.", "¡Tus cartas boca arriba pueden seguir la racha! Tócalas para jugarlas también.");
            Add("Keep going? Play a face-up {0} (a 3 or an Ace joins too), or END TURN", "Grasz dalej? Zagraj odkrytą kartę {0} (3 lub As też pasuje) albo KONIEC TURY", "¿Sigues? Juega un {0} boca arriba (un 3 o un As también vale) o TERMINAR TURNO");
            Add("Only a {0}, a 3 or an Ace carries the run on", "Serię kontynuuje tylko {0}, 3 lub As", "Solo un {0}, un 3 o un As sigue la racha");
            Add("Turn over a face-down card, or end your turn", "Odkryj zakrytą kartę albo zakończ turę", "Gira una carta boca abajo o termina tu turno");
            Add("Cards played together must be the same rank (3s and Aces can join any)", "Karty zagrywane razem muszą mieć tę samą wartość (3 i As pasują do każdej)", "Las cartas jugadas juntas deben ser del mismo valor (los 3 y los Ases valen con cualquiera)");
            Add("There's nothing to finish", "Nie ma czego kończyć", "No hay nada que terminar");
            Add("1 deck", "1 talia", "1 baraja");
            Add("{0} decks", "talie: {0}", "{0} barajas");
            Add("{0} cards in hand", "karty w ręce: {0}", "{0} cartas en la mano");
            Add("swap first", "najpierw zamiana", "intercambio primero");
            Add("no four of a kind burns", "czwórka nie pali", "cuatro iguales no queman");
            Add("{0} players, 1 deck ({1} cards)", "Graczy: {0}, 1 talia ({1} kart)", "{0} jugadores, 1 baraja ({1} cartas)");
            Add("{0} players, {1} decks ({2} cards)", "Graczy: {0}, talie: {1} ({2} kart)", "{0} jugadores, {1} barajas ({2} cartas)");
            Add("Custom: your own mix of the options below.", "Własny: twoje połączenie opcji poniżej.", "Personalizado: tu propia mezcla de las opciones de abajo.");
            Add("The school rules: one deck (two for big tables), 3 cards in hand.",
                "Zasady ze szkoły: jedna talia (dwie przy dużym stole), 3 karty w ręce.",
                "Las reglas del colegio: una baraja (dos en mesas grandes), 3 cartas en la mano.");
            Add("Two decks shuffled together: a longer game with twice the 10s and 2s, and more four of a kinds.",
                "Dwie potasowane talie: dłuższa gra z dwa razy większą liczbą dziesiątek i dwójek oraz częstszymi czwórkami.",
                "Dos barajas mezcladas: una partida más larga con el doble de 10 y 2, y más cuatro iguales.");
            Add("Swap before play, and 4 cards in hand for more choice every turn.",
                "Zamiana przed grą i 4 karty w ręce, czyli większy wybór w każdej turze.",
                "Intercambio antes de jugar y 4 cartas en la mano para elegir más en cada turno.");
            Add("Three decks, 5 cards in hand and Swap before play. Anything can happen!",
                "Trzy talie, 5 kart w ręce i zamiana przed grą. Wszystko może się zdarzyć!",
                "Tres barajas, 5 cartas en la mano e intercambio antes de jugar. ¡Puede pasar de todo!");
            Add("Four cards of the same rank in a row on top of the pile burn it, even if different players put them there.\n\n" +
                "Whoever completes the four goes again, just like after a 10.\n\n" +
                "Turn it off for longer games where only 10s burn the pile.",
                "Cztery karty tej samej wartości z rzędu na wierzchu stosu palą go, nawet jeśli położyli je różni gracze.\n\n" +
                "Kto dołoży czwartą kartę, gra jeszcze raz, tak jak po 10.\n\n" +
                "Wyłącz to, by grać dłużej: wtedy stos palą tylko dziesiątki.",
                "Cuatro cartas del mismo valor seguidas encima del montón lo queman, aunque las pusieran jugadores distintos.\n\n" +
                "Quien completa los cuatro vuelve a jugar, igual que tras un 10.\n\n" +
                "Desactívalo para partidas más largas en las que solo los 10 queman el montón.");
            Add("How many 52-card decks are shuffled together. Auto uses one deck, or two for 6 or more players.\n\n" +
                "More decks mean a longer game with more 10s, 2s and Aces, and four of a kinds come up more often.\n\n" +
                "If the table needs more cards for the deal, another deck is added automatically.",
                "Ile 52-kartowych talii tasujemy razem. Auto to jedna talia albo dwie przy 6 lub więcej graczach.\n\n" +
                "Więcej talii to dłuższa gra z większą liczbą dziesiątek, dwójek i asów, a czwórki zdarzają się częściej.\n\n" +
                "Jeśli do rozdania potrzeba więcej kart, kolejna talia dochodzi sama.",
                "Cuántas barajas de 52 cartas se mezclan. Auto usa una baraja, o dos con 6 jugadores o más.\n\n" +
                "Más barajas significan una partida más larga con más 10, 2 y ases, y los cuatro iguales salen más a menudo.\n\n" +
                "Si la mesa necesita más cartas para repartir, se añade otra baraja automáticamente.");
            Add("No such player", "Nie ma takiego gracza", "Ese jugador no existe");
            Add("You've already pressed Ready", "Już naciśnięto Gotowe", "Ya has pulsado Listo");

            Add(UIKit.SwapInfoText,
                "Opcjonalny tryb gry. Po rozdaniu, a przed pierwszą turą, każdy może zamieniać karty między ręką a odkrytymi kartami.\n\n" +
                "Dotknij karty w ręce, a potem jednej z odkrytych kart, aby je zamienić. Naciśnij GOTOWE, gdy skończysz. Gra zaczyna się, gdy wszyscy są gotowi.\n\n" +
                "Wskazówka: mocne karty (10, 2, Asy i wysokie karty) połóż odkryte na koniec gry, a niskie zostaw w ręce, by zagrać je wcześnie.",
                "Un modo de juego opcional. Tras el reparto, y antes del primer turno, todos pueden cambiar cartas entre su mano y sus cartas boca arriba.\n\n" +
                "Toca una carta de tu mano y luego una de tus cartas boca arriba para cambiarlas. Pulsa LISTO cuando quieras. La partida empieza cuando todos están listos.\n\n" +
                "Consejo: pon las cartas fuertes (10, 2, Ases y cartas altas) boca arriba para el final, y guarda las bajas en la mano para jugarlas pronto.");

            // rematch
            Add("Rematch", "Rewanż", "Revancha");
            Add("Rematch:", "Rewanż:", "Revancha:");
            Add("Ask for a rematch", "Poproś o rewanż", "Pedir la revancha");
            Add("Asked!", "Wysłano!", "¡Pedida!");
            Add("{0} wants a rematch!", "{0} chce rewanżu!", "¡{0} quiere la revancha!");
            Add("Play a game", "Zagraj grę", "Jugar una partida");

            // streak reminders
            Add("Daily reminder", "Codzienne przypomnienie", "Recordatorio diario");
            Add("Want a reminder tomorrow so you keep your streak?", "Przypomnieć Ci jutro, żebyś nie stracił serii?", "¿Te lo recordamos mañana para que no pierdas la racha?");
            Add("Remind me", "Przypomnij mi", "Recuérdamelo");
            Add("No thanks", "Nie, dzięki", "No, gracias");
            Add("Notifications are off", "Powiadomienia są wyłączone", "Las notificaciones están desactivadas");
            Add("Shedhead isn't allowed to send notifications. You can allow them in your phone's settings.",
                "Shedhead nie może wysyłać powiadomień. Możesz na nie zezwolić w ustawieniach telefonu.",
                "Shedhead no tiene permiso para enviar notificaciones. Puedes permitirlas en los ajustes del móvil.");
            Add("OK", "OK", "Vale");
            Add("Your daily reward is waiting. Fancy a quick game?", "Czeka na Ciebie dzienna nagroda. Szybka partyjka?", "Tu recompensa diaria te espera. ¿Una partida rápida?");
            Add("Reminders", "Przypomnienia", "Recordatorios");
            Add("Your daily reward and new daily challenges are waiting. Fancy a quick game?", "Czekają na Ciebie dzienna nagroda i nowe codzienne wyzwania. Szybka partyjka?", "Tu recompensa diaria y nuevos desafíos diarios te esperan. ¿Una partida rápida?");
            Add("{0} ends tomorrow. Play now to collect your rewards!", "{0} kończy się jutro. Zagraj teraz i odbierz nagrody!", "{0} termina mañana. ¡Juega ahora para conseguir tus recompensas!");
            Add("{0} has started! Play for exclusive rewards.", "{0} już trwa! Graj o wyjątkowe nagrody.", "¡{0} ha empezado! Juega para ganar recompensas exclusivas.");

            // face-up pick-up (Q11)
            Add("No card can be played. Tap a face-up card to take it with the pile.", "Nie możesz nic zagrać. Dotknij odkrytej karty, aby wziąć ją razem ze stosem.", "No puedes jugar ninguna. Toca una carta boca arriba para llevártela con el montón.");
            Add("Tap the face-up card you want to take with the pile", "Dotknij odkrytej karty, którą chcesz wziąć ze stosem", "Toca la carta boca arriba que quieres llevarte con el montón");
            Add("Choose a face-up card to take with the pile", "Wybierz odkrytą kartę do wzięcia ze stosem", "Elige una carta boca arriba para llevártela con el montón");
            Add("None of your face-up cards can go on the pile. Tap the one you want to take into your hand, and you pick up the whole pile with it.",
                "Żadna z twoich odkrytych kart nie pasuje na stos. Dotknij tej, którą chcesz wziąć do ręki, a razem z nią zabierzesz cały stos.",
                "Ninguna de tus cartas boca arriba se puede poner en el montón. Toca la que quieras llevarte a la mano, y recogerás todo el montón con ella.");

            // profile pictures
            Add("Picture", "Zdjęcie", "Foto");
            Add("Your initial", "Twój inicjał", "Tu inicial");
            Add("Unlocks at level {0}", "Odblokowanie na poziomie {0}", "Se desbloquea en el nivel {0}");
            Add("You're level {0}. Play games to level up and unlock more pictures.", "Masz poziom {0}. Graj, by awansować i odblokować więcej zdjęć.", "Estás en el nivel {0}. Juega para subir de nivel y desbloquear más fotos.");
            Add("Spade", "Pik", "Picas");
            Add("Heart", "Kier", "Corazón");
            Add("Diamond", "Karo", "Diamante");
            Add("Club", "Trefl", "Trébol");
            Add("Star", "Gwiazda", "Estrella");
            Add("Smile", "Uśmiech", "Sonrisa");
            Add("Flame", "Płomień", "Llama");
            Add("Lightning", "Błyskawica", "Rayo");
            Add("Moon", "Księżyc", "Luna");
            Add("Sun", "Słońce", "Sol");
            Add("Cat", "Kot", "Gato");
            Add("Ghost", "Duszek", "Fantasmita");
            Add("Clover", "Koniczyna", "Trébol de la suerte");
            Add("Crown", "Korona", "Corona");
            Add("Rainbow", "Tęcza", "Arcoíris");

            // fonts, effects, win celebrations
            Add("Font", "Czcionka", "Fuente");
            Add("Win", "Wygrana", "Victoria");
            Add("Classic", "Klasyczna", "Clásica");
            Add("Typewriter", "Maszyna do pisania", "Máquina de escribir");
            Add("Marker", "Flamaster", "Rotulador");
            Add("Pixel", "Piksel", "Píxel");
            Add("Gold Rush", "Gorączka złota", "Fiebre del oro");
            Add("Galaxy", "Galaktyka", "Galaxia");
            Add("Toxic", "Toksyczny", "Tóxico");
            Add("Party", "Impreza", "Fiesta");
            Add("Shadow", "Cień", "Sombra");
            Add("Confetti", "Konfetti", "Confeti");
            Add("Fireworks", "Fajerwerki", "Fuegos artificiales");
            Add("Coin Shower", "Deszcz monet", "Lluvia de monedas");
            Add("Starburst", "Wybuch gwiazd", "Estallido de estrellas");
            Add("Bubbles", "Bańki", "Burbujas");
            Add("Name fonts: Google Fonts (SIL Open Font License and Apache License 2.0)",
                "Czcionki imion: Google Fonts (licencje SIL Open Font License i Apache 2.0)",
                "Fuentes de nombres: Google Fonts (licencias SIL Open Font License y Apache 2.0)");

            // premium range
            Add("PREMIUM", "PREMIUM", "PREMIUM");
            Add("Carbon Fibre", "Włókno węglowe", "Fibra de carbono");
            Add("Neon Grid", "Neonowa siatka", "Rejilla de neón");
            Add("Marble", "Marmur", "Mármol");
            Add("Gold Filigree", "Złota filigrana", "Filigrana de oro");
            Add("Royal Damask", "Królewski adamaszek", "Damasco real");
            Add("Dragon Scale", "Smocza łuska", "Escamas de dragón");
            Add("Holographic", "Holograficzny", "Holográfico");
            Add("Marble Hall", "Marmurowa sala", "Salón de mármol");
            Add("Royal Velvet", "Królewski aksamit", "Terciopelo real");
            Add("Neon Arcade", "Neonowy salon gier", "Salón recreativo neón");
            Add("Royal Ivory", "Królewska kość słoniowa", "Marfil real");
            Add("Obsidian Gold", "Obsydian i złoto", "Obsidiana y oro");
            Add("Rose Quartz", "Kwarc różowy", "Cuarzo rosa");
            Add("Emerald Prestige", "Szmaragdowy prestiż", "Prestigio esmeralda");
            Add("Neon Noir", "Neonowa noc", "Neón nocturno");

            // everyday backs and decks (solid, sci-fi, fantasy)
            Add("Jet Black", "Głęboka czerń", "Negro azabache");
            Add("Pearl White", "Perłowa biel", "Blanco perla");
            Add("Royal Blue", "Królewski błękit", "Azul real");
            Add("Crimson", "Karmazyn", "Carmesí");
            Add("Forest Green", "Leśna zieleń", "Verde bosque");
            Add("Royal Purple", "Królewski fiolet", "Púrpura real");
            Add("Sunset Orange", "Pomarańcz zachodu", "Naranja atardecer");
            Add("Bubblegum Pink", "Gumowy róż", "Rosa chicle");
            Add("Harlequin", "Arlekin", "Arlequín");
            Add("Sunburst", "Promienie słońca", "Rayos de sol");
            Add("Prism", "Pryzmat", "Prisma");
            Add("Circuit Board", "Płytka drukowana", "Placa de circuito");
            Add("Laser Grid", "Laserowa siatka", "Rejilla láser");
            Add("Hex Shield", "Heksagonalna tarcza", "Escudo hexagonal");
            Add("Cyber Circuit", "Cyberobwód", "Circuito cíber");
            Add("Deep Space", "Głęboki kosmos", "Espacio profundo");
            Add("Mystic Diamonds", "Mistyczne romby", "Rombos místicos");
            Add("Moonlit Sky", "Księżycowe niebo", "Cielo de luna");
            Add("Enchanted Night", "Zaczarowana noc", "Noche encantada");
            Add("Wyvern Scales", "Łuski wiwerny", "Escamas de guiverno");
            Add("Ruby Drake", "Rubinowy smok", "Dragón rubí");
            Add("Frost Crystal", "Lodowy kryształ", "Cristal de escarcha");
            Add("Desert Sand", "Piasek pustyni", "Arena del desierto");
            Add("Mint", "Mięta", "Menta");
            Add("Lavender", "Lawenda", "Lavanda");
            Add("Sky Blue", "Błękit nieba", "Azul cielo");
            Add("Wizard's Parchment", "Pergamin czarodzieja", "Pergamino de mago");
            Add("Crimson Night", "Karmazynowa noc", "Noche carmesí");
            Add("Cyber Teal", "Cybermorski", "Turquesa cíber");
            Add("Search by name...", "Szukaj po nazwie...", "Buscar por nombre...");
            Add("Nothing called \"{0}\" here.", "Nie ma tu nic o nazwie \"{0}\".", "No hay nada llamado \"{0}\" aquí.");
            Add("Found: {0}", "Znaleziono: {0}", "Encontrados: {0}");
            Add("All items", "Wszystkie", "Todos");
            Add("Not owned", "Nieposiadane", "Sin comprar");
            Add("You don't own any of these yet.", "Nie masz jeszcze żadnego z nich.", "Aún no tienes ninguno de estos.");
            Add("You own everything here!", "Masz tu wszystko!", "¡Lo tienes todo aquí!");
            Add("You own {0} of {1} here.", "Masz tu {0} z {1}.", "Tienes {0} de {1} aquí.");
            Add("You won a new {0}!", "Nowa nagroda: {0}!", "¡Has ganado: {0}!");
            Add("You bought a new {0}!", "Kupiono: {0}!", "¡Has comprado: {0}!");
            Add("Do you want to equip it?", "Chcesz to założyć?", "¿Quieres equiparlo?");
            Add("Equip it", "Załóż", "Equipar");
            Add("New picture unlocked!", "Nowy obrazek odblokowany!", "¡Nueva imagen desbloqueada!");
            // The Strike collections
            Add("Neon Circuit", "Neonowy obwód", "Circuito neón");
            Add("Carbon Strike", "Karbonowe uderzenie", "Golpe de carbono");
            Add("Frostbite", "Odmrożenie", "Congelación");
            Add("Biohazard", "Zagrożenie biologiczne", "Riesgo biológico");
            Add("Thunderstrike", "Uderzenie pioruna", "Golpe de trueno");
            Add("Blast Crew", "Ekipa wybuchowa", "Equipo explosivo");
            Add("Sanctuary", "Sanktuarium", "Santuario");
            Add("Shadow Veil", "Zasłona cienia", "Velo de sombra");
            Add("Sky Ronin", "Niebiański ronin", "Ronin del cielo");
            Add("Overload", "Przeciążenie", "Sobrecarga");
            Add("Kaboom", "Kabum", "Kabum");
            Add("Gale", "Wichura", "Vendaval");
            Add("Neon Surge", "Neonowy impuls", "Oleada neón");
            Add("Firestorm", "Burza ognia", "Tormenta de fuego");
            Add("Blizzard", "Zamieć", "Ventisca");
            Add("Toxic Bloom", "Toksyczny rozkwit", "Flor tóxica");
            Add("Thunderclap", "Grzmot", "Trueno");
            Add("Paint Bomb", "Bomba z farbą", "Bomba de pintura");
            Add("Healing Bloom", "Leczniczy rozkwit", "Flor sanadora");
            Add("Smoke Bomb", "Bomba dymna", "Bomba de humo");
            Add("Gale Force", "Siła wichury", "Fuerza del vendaval");
            Add("Syrenka", "Syrenka", "Syrenka");
            Add("Tidal Wave", "Fala przypływu", "Maremoto");
            Add("Pearl Tide", "Perłowy przypływ", "Marea de perlas");
            Add("Wild West", "Dziki Zachód", "Salvaje Oeste");
            Add("Stampede", "Stado w pędzie", "Estampida");
            Add("Hoedown", "Potańcówka", "Fiesta vaquera");
            Add("Encore", "Bis", "Bis");
            Add("Crescendo", "Crescendo", "Crescendo");
            Add("Victory Melody", "Melodia zwycięstwa", "Melodía de la victoria");
            Add("Matchday Red", "Dzień meczowy: czerwoni", "Día de partido: rojo");
            Add("Matchday Blue", "Dzień meczowy: niebiescy", "Día de partido: azul");
            Add("Top Corner", "W okienko", "Por la escuadra");
            Add("Screamer", "Petarda", "Golazo");
            Add("Red Roar", "Czerwony ryk", "Rugido rojo");
            Add("Blue Roar", "Niebieski ryk", "Rugido azul");
            // Daily games, random online games and adding friends
            Add("Daily games", "Gry dnia", "Juegos diarios");
            Add("New games in {0}h {1}m", "Nowe gry za {0} godz. {1} min", "Juegos nuevos en {0} h {1} min");
            Add("Higher or Lower", "Wyżej czy niżej", "Mayor o menor");
            Add("Will the next card be higher or lower than 7?", "Czy następna karta będzie wyższa czy niższa od 7?", "¿La próxima carta será mayor o menor que 7?");
            Add("HIGHER", "WYŻEJ", "MAYOR");
            Add("LOWER", "NIŻEJ", "MENOR");
            Add("It's 50/50. Get 3 in a row for the top prize!", "Szanse 50/50. Trafij 3 razy z rzędu po główną nagrodę!", "Es 50/50. ¡Acierta 3 seguidas para el premio mayor!");
            Add("No luck today. Try again tomorrow!", "Dziś bez szczęścia. Spróbuj jutro!", "Hoy no hubo suerte. ¡Prueba mañana!");
            Add("{0} in a row today: {1} coins!", "Dziś z rzędu: {0}. Monety: {1}!", "¡{0} seguidas hoy: {1} monedas!");
            Add("Correct!", "Dobrze!", "¡Correcto!");
            Add("{0} in a row! Call the next one.", "Z rzędu: {0}! Zgaduj dalej.", "¡{0} seguidas! Adivina la siguiente.");
            Add("Quick Duel", "Szybki pojedynek", "Duelo rápido");
            Add("You against one computer: 3 face-down cards and {0} in your hand. No deck. First to run out of cards wins!",
                "Ty kontra jeden komputer: 3 zakryte karty i {0} na ręce. Bez talii. Wygrywa ten, kto pierwszy pozbędzie się kart!",
                "Tú contra un ordenador: 3 cartas boca abajo y {0} en la mano. Sin mazo. ¡Gana quien se quede antes sin cartas!");
            Add("Win: {0} coins", "Wygrana: {0} monet", "Ganas: {0} monedas");
            Add("Lose: {0} coins", "Przegrana: {0} monet", "Pierdes: {0} monedas");
            Add("Win streak: {0}. Win the next one for +{1} extra coins.", "Seria wygranych: {0}. Wygraj kolejny po +{1} monet.", "Racha de victorias: {0}. Gana el próximo y llévate +{1} monedas extra.");
            Add("Win on more than one day in a row for up to +{0} extra coins.", "Wygrywaj dzień po dniu i zdobądź do +{0} dodatkowych monet.", "Gana varios días seguidos y consigue hasta +{0} monedas extra.");
            Add("Today's prize is used. You can still play for fun.", "Dzisiejsza nagroda wykorzystana. Nadal możesz grać dla zabawy.", "El premio de hoy ya está usado. Puedes seguir jugando por diversión.");
            Add("Play for fun", "Graj dla zabawy", "Jugar por diversión");
            Add("You win the duel!", "Wygrywasz pojedynek!", "¡Ganas el duelo!");
            Add("Beaten this time!", "Tym razem porażka!", "¡Esta vez has perdido!");
            Add("Just for fun: no coins for this one.", "Dla zabawy: tym razem bez monet.", "Por diversión: esta no da monedas.");
            Add("Win streak: {0} (+{1} coins included)", "Seria wygranych: {0} (w tym +{1} monet)", "Racha de victorias: {0} (+{1} monedas incluidas)");
            Add("Win again tomorrow to start a streak bonus.", "Wygraj też jutro, aby zacząć serię z premią.", "Gana también mañana para empezar una racha con premio.");
            Add("Come back tomorrow for another go.", "Wróć jutro po kolejną próbę.", "Vuelve mañana para intentarlo otra vez.");
            Add("Next duel for coins in {0}h {1}m", "Następny pojedynek o monety za {0} godz. {1} min", "Próximo duelo por monedas en {0} h {1} min");
            Add("Play with friends", "Graj ze znajomymi", "Juega con amigos");
            Add("Share a join code. You start whenever you're ready.", "Wyślij kod dołączenia. Zaczynasz, kiedy chcesz.", "Comparte un código. Empiezas cuando quieras.");
            Add("Play with anyone. It starts 30 seconds after someone joins.", "Graj z kimkolwiek. Start 30 sekund po dołączeniu gracza.", "Con cualquiera. Empieza 30 s después de unirse alguien.");
            Add("Host a random game", "Stwórz losową grę", "Crear partida aleatoria");
            Add("Join a random game", "Dołącz do losowej gry", "Unirse a una aleatoria");
            Add("Opening a random game...", "Otwieranie losowej gry...", "Abriendo una partida aleatoria...");
            Add("Looking for a random game to join...", "Szukanie losowej gry...", "Buscando una partida aleatoria...");
            Add("No random games are open right now. Host one, and someone can join you.",
                "Nie ma teraz otwartych losowych gier. Stwórz własną, a ktoś może dołączyć.",
                "Ahora no hay partidas aleatorias abiertas. Crea una y alguien podrá unirse.");
            Add("Play a random game", "Zagraj losową grę", "Partida aleatoria");
            Add("Random game", "Losowa gra", "Partida aleatoria");
            Add("Waiting for someone to join... You can add computer players and start any time.",
                "Czekanie, aż ktoś dołączy... Możesz dodać graczy komputerowych i zacząć w każdej chwili.",
                "Esperando a que alguien se una... Puedes añadir jugadores del ordenador y empezar cuando quieras.");
            Add("Found a game! Joining...", "Znaleziono grę! Dołączanie...", "¡Partida encontrada! Uniéndose...");
            Add("The game starts in a few seconds...", "Gra zacznie się za kilka sekund...", "La partida empieza en unos segundos...");
            Add("Starting in {0}...", "Start za {0}...", "Empieza en {0}...");
            Add("Couldn't find a random game. {0}", "Nie udało się znaleźć losowej gry. {0}", "No se pudo encontrar una partida aleatoria. {0}");
            Add("+ Friend", "+ Znajomy", "+ Amigo");
            Add("Friend", "Znajomy", "Amigo");
            Add("Added!", "Dodano!", "¡Añadido!");
            Add("Recently played", "Ostatnio grane", "Jugadores recientes");
            Add("People from your random games. Add the ones you'd like on your leaderboard.",
                "Osoby z twoich losowych gier. Dodaj te, które chcesz mieć w rankingu.",
                "Gente de tus partidas aleatorias. Añade a quien quieras en tu clasificación.");

            // how to play
            Add(MainMenuController.RulesText,
                "<b><color=#F2C24D>Cel</color></b>\nPozbądź się wszystkich kart. Gra toczy się, aż wszyscy skończą, więc liczy się każde miejsce od 1. do ostatniego.\n\n" +
                "<b><color=#F2C24D>Przygotowanie</color></b>\nKażdy dostaje 3 zakryte karty, 3 odkryte karty na nich i 3 karty do ręki. Reszta tworzy talię. Przy 6 lub więcej graczach używa się dwóch talii.\n\n" +
                "<b><color=#F2C24D>Twoja tura</color></b>\nZagraj kartę równą lub wyższą od karty na wierzchu stosu (2 najniższa, As najwyższy). Możesz zagrać kilka kart tej samej wartości naraz, ale nie musisz. Dopóki jest talia, dobieraj do 3 kart. Jeśli nie możesz zagrać, bierzesz cały stos. Możesz też sam zdecydować się wziąć stos zamiast grać, dopóki masz karty w ręce: zachowaj swoje 2 i 10 albo zbierz stos wysokich kart.\n\n" +
                "<b><color=#F2C24D>Karty specjalne</color></b>\n" +
                "<b>2</b>  Reset. Można ją położyć na wszystko oprócz WYŻEJ niż 7; następny gracz może zagrać dowolną kartę.\n" +
                "<b>3</b>  Kopia. Można ją położyć na wszystko oprócz WYŻEJ niż 7 i kopiuje kartę pod sobą, razem z jej mocą (3 na 8 pomija, na Damie zmienia kierunek). Zagrana z innymi kartami liczy się jak one (9 9 3 to trzy 9). Na pustym stosie to zwykła 3.\n" +
                "<b>7</b>  Wybierz WYŻEJ lub NIŻEJ. Następny gracz musi zagrać wyżej lub niżej niż 7.\n" +
                "<b>8</b>  Pominięcie. Każda 8 pomija jednego gracza (dwie 8 pomijają dwóch). W grze 1 na 1 8 pomija przeciwnika, więc grasz jeszcze raz. Gdy 8 ma cię pominąć, a masz 8 (lub asa, który liczy się jak 8), zagraj ją, by przekazać pominięcie dalej: pominięcia się sumują i trafiają na kolejnych graczy.\n" +
                "<b>10</b>  Spalenie. Usuwa stos z gry, a Ty grasz jeszcze raz.\n" +
                "<b>Dama</b>  Zmienia kierunek gry.\n" +
                "<b>As</b>  Wybierz, jako co się liczy: dowolna wartość równa lub wyższa od stosu (na Walecie może być W, D, K lub A, nigdy 9). Ma też moc tej karty: jako 8 pomija, jako Dama zmienia kierunek, jako 7 wybierasz WYŻEJ lub NIŻEJ, a jako 2 resetuje. Na NIŻEJ niż 7 może być 2-6. Albo użyj go jako 10, by spalić stos. Zagrany z innymi kartami liczy się jak one, tak jak 3 (W W A to trzy Walety).\n" +
                "<b>Kareta</b>  Cztery karty tej samej wartości z rzędu na stosie (zagrane razem albo po kolei przez różnych graczy) spalają go, a kto dołożył czwartą, gra jeszcze raz.\n\n" +
                "<b><color=#F2C24D>Trzy etapy</color></b>\n1. Graj z ręki, aż skończy się talia i opróżnisz rękę. Gdy ostatnie karty opróżnią rękę, możesz kontynuować serię odkrytymi kartami tej samej wartości (3 lub As też pasuje), a przy pustym odkrytym rzędzie zakrytymi: W W A, a potem odkryty W to cztery Walety. A jeśli dobrana z talii karta pasuje do tej, którą właśnie zagrałeś, możesz zagrać ją też (gra ci powie).\n" +
                "2. Potem zagraj odkryte karty. Jeśli żadnej nie możesz zagrać, bierzesz stos i jedną wybraną odkrytą kartę do ręki. Gdy zagrasz ostatnią odkrytą kartę, możesz odkryć zakrytą kartę, by kontynuować serię: ta sama wartość (lub 3) też się zagrywa; każda inna trafia do ręki.\n3. Na końcu zakryte karty, odkrywane po jednej bez patrzenia. Jeśli karty nie można zagrać, bierzesz z nią stos i musisz znowu opróżnić rękę. Jeśli można, możesz odkryć kolejną: ta sama wartość (lub 3) też się zagrywa i możesz grać dalej; każda inna trafia do ręki. Albo naciśnij KONIEC TURY.\n\n" +
                "<b><color=#F2C24D>Zasady domowe</color></b>\nKażdą moc karty można wyłączyć w Zasadach domowych (Jeden gracz albo pokój gospodarza). Wyłączona karta gra jak zwykła karta o swojej wartości.\n\n" +
                "<b><color=#F2C24D>Opcjonalnie: Zamiana przed grą</color></b>\nWłącz ją w trybie Jeden gracz (lub jako gospodarz pokoju). Po rozdaniu możesz zamieniać karty z ręki z odkrytymi kartami: dotknij karty w ręce, a potem odkrytej karty. Naciśnij GOTOWE, gdy skończysz; gra zaczyna się, gdy wszyscy są gotowi.\n\n" +
                "<b><color=#F2C24D>Sterowanie</color></b>\nPrzeciągnij kartę na stos, aby ją zagrać. Albo dotknij kart, aby je wybrać (dotknij ponownie, aby odznaczyć) i naciśnij ZAGRAJ. Aby zagrać kilka kart tej samej wartości, dotknij wszystkich i przeciągnij jedną. Karty, których nie możesz zagrać, są przyciemnione; dotknij jednej, aby zobaczyć dlaczego. Strzałki wokół stołu pokazują kierunek gry. Dotknij stosu, aby zobaczyć wszystkie jego karty.\n\n" +
                "<b><color=#F2C24D>Klawiatura (PC)</color></b>\n1-9 wybiera kartę, Enter lub Spacja zagrywa, P bierze stos, H lub L wybiera wyżej lub niżej, J Q K A lub 2-9 ustala wartość Asa (B spala), S sortuje rękę, V pokazuje stos, F zmienia tempo gry (gra pojedyncza), Esc otwiera menu.",
                "<b><color=#F2C24D>Objetivo</color></b>\nQuédate sin cartas. La partida sigue hasta que todos terminan, así que cada puesto, del 1.º al último, cuenta.\n\n" +
                "<b><color=#F2C24D>Preparación</color></b>\nCada jugador recibe 3 cartas boca abajo, 3 boca arriba encima y 3 en la mano. El resto forma el mazo. Con 6 o más jugadores se usan dos barajas.\n\n" +
                "<b><color=#F2C24D>Tu turno</color></b>\nJuega una carta igual o mayor que la de arriba del montón (el 2 es la más baja, el As la más alta). Puedes jugar varias cartas del mismo valor a la vez, pero no es obligatorio. Mientras quede mazo, roba hasta tener 3 cartas. Si no puedes jugar, recoges todo el montón. También puedes elegir recoger el montón en vez de jugar, mientras tengas cartas en la mano: guarda tus 2 y 10, o llévate un montón de cartas altas.\n\n" +
                "<b><color=#F2C24D>Cartas especiales</color></b>\n" +
                "<b>2</b>  Reinicio. Va sobre cualquier carta salvo un 7 MAYOR; el siguiente jugador puede jugar lo que quiera.\n" +
                "<b>3</b>  Copia. Va sobre cualquier carta salvo un 7 MAYOR y copia la carta de debajo, con su poder (un 3 sobre un 8 salta, sobre una Reina invierte el sentido). Jugado con otras cartas cuenta como ellas (9 9 3 son tres 9). Sobre un montón vacío es solo un 3.\n" +
                "<b>7</b>  Canta MAYOR o MENOR. El siguiente jugador debe jugar más alto o más bajo que 7.\n" +
                "<b>8</b>  Salto. Cada 8 salta a un jugador (dos 8 saltan a dos). En un 1 contra 1 el 8 salta al rival, así que vuelves a jugar. Si un 8 va a saltarte y tienes un 8 (o un as, que cuenta como 8), juégalo para pasar el salto: los saltos se suman y caen en los siguientes jugadores.\n" +
                "<b>10</b>  Quemar. Retira el montón del juego y vuelves a jugar.\n" +
                "<b>Reina</b>  Cambia el sentido del juego.\n" +
                "<b>As</b>  Elige cuánto vale: cualquier valor que iguale o supere el montón (sobre una Jota puede ser J, Q, K o A, nunca 9). También tiene el poder de esa carta: como 8 salta, como Reina cambia el sentido, como 7 pides MAYOR o MENOR, y como 2 reinicia. Sobre un 7 MENOR puede ser 2-6. O úsalo como un 10 para quemar el montón. Jugado con otras cartas cuenta como ellas, igual que un 3 (J J A son tres Jotas).\n" +
                "<b>Póker</b>  Cuatro cartas del mismo valor seguidas en el montón (jugadas juntas o una tras otra por distintos jugadores) lo queman, y quien completa las cuatro vuelve a jugar.\n\n" +
                "<b><color=#F2C24D>Las tres fases</color></b>\n1. Juega de tu mano hasta que se acabe el mazo y vacíes la mano. Si tus últimas cartas vacían la mano, puedes seguir la racha con cartas boca arriba del mismo valor (un 3 o un As también vale), o boca abajo si no te quedan boca arriba: J J A y luego una J boca arriba son cuatro Jotas. Y si la carta que robas del mazo coincide con la que acabas de jugar, también puedes jugarla (el juego te avisa).\n" +
                "2. Luego juega tus cartas boca arriba. Si no puedes jugar ninguna, recoges el montón y te llevas a la mano una carta boca arriba a tu elección. Al jugar tu última carta boca arriba, puedes girar una carta boca abajo para seguir la racha: el mismo valor (o un 3) también se juega; cualquier otra va a tu mano.\n3. Por último tus cartas boca abajo, girándolas de una en una sin mirar. Si la carta no se puede jugar, recoges el montón con ella y debes vaciar la mano otra vez. Si se puede, puedes girar otra: el mismo valor (o un 3) también se juega y puedes seguir; cualquier otra va a tu mano. O pulsa TERMINAR TURNO.\n\n" +
                "<b><color=#F2C24D>Reglas de la casa</color></b>\nCada poder de carta se puede desactivar en Reglas de la casa (Un jugador o la sala del anfitrión). Una carta desactivada se juega como una carta normal de su valor.\n\n" +
                "<b><color=#F2C24D>Opcional: Intercambio antes de jugar</color></b>\nActívalo en Un jugador (o como anfitrión en una sala). Tras el reparto, cambia las cartas de tu mano por tus cartas boca arriba: toca una carta de la mano y luego una boca arriba. Pulsa LISTO cuando quieras; la partida empieza cuando todos están listos.\n\n" +
                "<b><color=#F2C24D>Controles</color></b>\nArrastra una carta al montón para jugarla. O toca cartas para elegirlas (toca otra vez para quitarlas) y pulsa JUGAR. Para jugar varias del mismo valor, tócalas todas y arrastra una. Las cartas que no puedes jugar se ven oscuras; toca una para ver por qué. Las flechas alrededor de la mesa muestran el sentido del juego. Toca el montón para ver todas sus cartas.\n\n" +
                "<b><color=#F2C24D>Teclado (PC)</color></b>\n1-9 elige una carta, Enter o Espacio juega, P recoge el montón, H o L canta mayor o menor, J Q K A o 2-9 eligen el valor del As (B quema), S ordena tu mano, V muestra el montón, F cambia la velocidad del juego (un jugador), Esc abre el menú.");

            // Most specific patterns first, so "Needs J or higher" matches "Needs {0} or higher", not "{0} or higher".
            patterns.Sort((a, b) => (b.prefix.Length + b.suffix.Length).CompareTo(a.prefix.Length + a.suffix.Length));
        }
    }
}
