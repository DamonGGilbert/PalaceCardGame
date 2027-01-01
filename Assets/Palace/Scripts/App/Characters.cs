using System;
using System.Collections.Generic;

namespace Palace
{
    // Computer players with a name, portrait, look and sayings of their own. They play like any other computer.
    public sealed class Character
    {
        public string Name, Picture;                          // Picture: one of CharacterArt.Cast or Names
        public string Frame, Banner, Back, NameStyle;         // cosmetic ids
        public FxStyle Burn;
        public CelebrationStyle Win;
        public int Level;
        public (string en, string pl, string es)[] Lines;     // one for each Moment, in order

        // What sets them off, what they say (a Reactions index or one of the specials below) and how often.
        public When Triggers;
        public int[] Says;
        public double Chance = 0.5;
        public float Delay = 0.5f;
        public Wobble Moves;                                  // how their portrait moves when they talk
        public Sfx? Voice;

        public const int Quirk = -1, Quirk2 = -2, Echo = -3;  // their own two quirk lines, or whatever was just said
    }

    [Flags] public enum When { OthersBurn = 1, OthersPickUp = 2, OthersSkip = 4, OthersPlay = 8, OwnPlay = 16, SomeoneTalks = 32 }

    public enum Wobble { Rumble, Nod, Lunge, Shake, Grow, Jitter, Sway, Spin, Float, Sulk, Click, Hop }

    public enum Moment { Hello, Burn, BurnAgain, PickUp, Skipped, Win, Lose, Quip, Quirk, Quirk2, Poked }

    public static class Characters
    {
        // Off for now: some players found them creepy. To bring them back, set this to true and move the pictures
        // in Art/Characters~ (Unity skips that folder, so they aren't in the game) back to Resources/Cast.
        public static readonly bool On = false;

        public const int Moments = 11; // Poked is never said now, but online games send lines by number, so it keeps its place

        public static readonly Character[] All =
        {
            new Character
            {
                Name = "Big Van Stan", Picture = "Monster Van", Frame = "frame_caution", Banner = "cbn_racing", Back = "cb_flames", NameStyle = "name_fire",
                Burn = FxStyle.Kaboom, Win = CelebrationStyle.CheckeredFlag, Level = 34,
                Triggers = When.OthersBurn | When.OthersPickUp | When.OthersSkip | When.OthersPlay | When.SomeoneTalks, Chance = 0.75, Delay = 0.4f, Moves = Wobble.Rumble, Voice = Sfx.Horn,
                Says = new[] { Reactions.NiceShot, Reactions.WhatASave, Reactions.NiceShot, Reactions.WhatASave, Character.Quirk, Character.Quirk2 },
                Lines = new[]
                {
                    ("Beep beep! Big van coming through!", "Bip bip! Jedzie wielki van!", "¡Piip piip! ¡Paso a la furgoneta!"),
                    ("Flattened it!", "Rozjechane!", "¡Aplastado!"),
                    ("That's what the big wheels are for.", "Po to mam wielkie koła.", "Para eso son las ruedas grandes."),
                    ("It's fine, I've got loads of room.", "Spokojnie, mam dużo miejsca.", "Tranquilos, me sobra sitio."),
                    ("Stuck in traffic again.", "Znowu korki.", "Otra vez en un atasco."),
                    ("Parked it in first place!", "Zaparkowane na pierwszym miejscu!", "¡Aparcada en primer lugar!"),
                    ("Anyone know a good mechanic?", "Zna ktoś dobrego mechanika?", "¿Conocéis a un buen mecánico?"),
                    ("I need three parking spaces.", "Potrzebuję trzech miejsc parkingowych.", "Necesito tres plazas de aparcamiento."),
                    ("Wow! Wow! Wow!", "Wow! Wow! Wow!", "¡Hala! ¡Hala! ¡Hala!"),
                    ("Great pass! (Nobody passed.)", "Świetne podanie! (Nikt nie podawał.)", "¡Gran pase! (Nadie ha pasado.)"),
                    ("Oi! Mind the paintwork!", "Ej! Uważaj na lakier!", "¡Eh! ¡Cuidado con la pintura!")
                }
            },
            new Character
            {
                Name = "Granny Smash", Picture = "Granny Apple", Frame = "frame_pearl", Banner = "cbn_flowers", Back = "cb_flowers", NameStyle = "name_gold",
                Burn = FxStyle.Sanctuary, Win = CelebrationStyle.HealingBloom, Level = 48,
                Triggers = When.OthersPickUp | When.OthersPlay, Chance = 0.6, Delay = 0.8f, Moves = Wobble.Nod,
                Says = new[] { Character.Quirk, Character.Quirk2, Reactions.Emoji(Reactions.Heart) },
                Lines = new[]
                {
                    ("Hello, dears. Biscuit, anyone?", "Witajcie, kochani. Ciasteczko?", "Hola, cielos. ¿Una galletita?"),
                    ("Oops! Did Granny do that?", "Ojej! To babcia zrobiła?", "¡Uy! ¿Eso lo hizo la abuela?"),
                    ("In my day we burnt piles by hand.", "Za moich czasów paliło się stosy ręcznie.", "En mis tiempos lo quemábamos a mano."),
                    ("More cards? How lovely, dear.", "Więcej kart? Jak miło, kochanie.", "¿Más cartas? Qué detalle, cariño."),
                    ("I'll just finish my tea, then.", "To ja dokończę herbatkę.", "Pues me termino el té."),
                    ("Granny's still got it!", "Babcia wciąż to ma!", "¡La abuela sigue en forma!"),
                    ("I let you win, sweethearts.", "Dałam wam wygrać, skarby.", "Os he dejado ganar, tesoros."),
                    ("Sit up straight, dear.", "Nie garb się, kochanie.", "Siéntate derecho, cielo."),
                    ("Oh, you poor love. Have a biscuit.", "Biedactwo. Masz ciasteczko.", "Ay, cielo. Toma una galletita."),
                    ("Lovely card, that. Very smart.", "Śliczna karta. Bardzo elegancka.", "Qué carta tan mona. Muy elegante."),
                    ("That tickles! Stop it, you rascal!", "To łaskocze! Przestań, łobuzie!", "¡Que me haces cosquillas, granuja!")
                }
            },
            new Character
            {
                Name = "Gary the Goose", Picture = "Goose", Frame = "frame_ocean", Banner = "cbn_ocean", Back = "cb_waves", NameStyle = "name_ice",
                Burn = FxStyle.Water, Win = CelebrationStyle.Bubbles, Level = 13,
                Triggers = When.SomeoneTalks | When.OthersPlay | When.OthersSkip, Chance = 0.8, Delay = 0.3f, Moves = Wobble.Lunge, Voice = Sfx.Honk,
                Says = new[] { Character.Quirk, Character.Quirk2, Character.Quirk },
                Lines = new[]
                {
                    ("Honk.", "Gę.", "Honk."),
                    ("HONK HONK HONK!", "GĘ GĘ GĘ!", "¡HONK HONK HONK!"),
                    ("Honk! (That means fire.)", "Gę! (To znaczy ogień.)", "¡Honk! (Significa fuego.)"),
                    ("...honk.", "...gę.", "...honk."),
                    ("Honk?!", "Gę?!", "¿¡Honk!?"),
                    ("VICTORY HONK!", "ZWYCIĘSKIE GĘ!", "¡HONK DE VICTORIA!"),
                    ("Sad honk.", "Smutne gę.", "Honk triste."),
                    ("Honk honk?", "Gę gę?", "¿Honk honk?"),
                    ("Honk!", "Gę!", "¡Honk!"),
                    ("HONK?", "GĘ?", "¿HONK?"),
                    ("HISSSSSS!", "SYYYYYK!", "¡FSSSSSS!")
                }
            },
            new Character
            {
                Name = "Sir Losealot", Picture = "Knight", Frame = "frame_double_silver", Banner = "cbn_tartan", Back = "cb_harlequin", NameStyle = "name_royal",
                Burn = FxStyle.CarbonStrike, Win = CelebrationStyle.Starburst, Level = 3,
                Triggers = When.OthersBurn | When.OthersPickUp | When.OthersPlay | When.OwnPlay, Chance = 0.5, Delay = 0.7f, Moves = Wobble.Shake,
                Says = new[] { Character.Quirk, Reactions.GoodGame, Character.Quirk2 },
                Lines = new[]
                {
                    ("Good day, noble card folk!", "Witajcie, szlachetni karciarze!", "¡Salud, nobles jugadores!"),
                    ("Behold my flaming sword!", "Oto mój płonący miecz!", "¡Mirad mi espada en llamas!"),
                    ("The pile is vanquished!", "Stos pokonany!", "¡El montón ha sido vencido!"),
                    ("A mere trifle. I can carry it.", "Drobnostka. Uniosę to.", "Una menudencia. Puedo cargarlo."),
                    ("My horse shall hear of this!", "Mój koń się o tym dowie!", "¡Mi caballo se enterará de esto!"),
                    ("Wait... I won? I never win!", "Zaraz... wygrałem? Nigdy nie wygrywam!", "Un momento... ¿he ganado? ¡Si nunca gano!"),
                    ("As the prophecy foretold.", "Tak głosiła przepowiednia.", "Tal y como decía la profecía."),
                    ("Has anyone seen my horse?", "Widział ktoś mojego konia?", "¿Alguien ha visto mi caballo?"),
                    ("Good game! Wait, it isn't over?", "Dobra gra! Zaraz, to nie koniec?", "¡Buena partida! ¿Ah, que no ha acabado?"),
                    ("Excellent move, worthy rival!", "Świetny ruch, godny rywalu!", "¡Gran jugada, digno rival!"),
                    ("Unhand my helmet at once!", "Zostaw mój hełm w tej chwili!", "¡Suelta mi yelmo ahora mismo!")
                }
            },
            new Character
            {
                Name = "Count Cardula", Picture = "Vampire", Frame = "frame_ruby", Banner = "cbn_starry", Back = "cb_moonlit", NameStyle = "name_neon",
                Burn = FxStyle.Bats, Win = CelebrationStyle.SmokeBomb, Level = 31,
                Triggers = When.OthersPickUp | When.SomeoneTalks, Chance = 0.6, Delay = 0.9f, Moves = Wobble.Grow,
                Says = new[] { Character.Quirk, Character.Quirk2, Reactions.Emoji(Reactions.Wink) },
                Lines = new[]
                {
                    ("Good evening. I never play before sunset.", "Dobry wieczór. Nie gram przed zmrokiem.", "Buenas noches. Nunca juego de día."),
                    ("Too bright! It burns!", "Za jasno! Parzy!", "¡Cuánta luz! ¡Quema!"),
                    ("Nothing like a bonfire at midnight.", "Nie ma to jak ognisko o północy.", "Nada como una hoguera a medianoche."),
                    ("My cape has pockets for these.", "Moja peleryna ma na to kieszenie.", "Mi capa tiene bolsillos para esto."),
                    ("I can wait. I have centuries.", "Poczekam. Mam całe wieki.", "Puedo esperar. Tengo siglos."),
                    ("Fang-tastic!", "Kły-tastycznie!", "¡Colmillo-tástico!"),
                    ("This really bites.", "To naprawdę kąsa.", "Esto sí que muerde."),
                    ("Is that garlic I smell?", "Czy ja czuję czosnek?", "¿Eso que huelo es ajo?"),
                    ("I counted them. That's a lot of cards.", "Policzyłem. To dużo kart.", "Las he contado. Son muchas cartas."),
                    ("Do not turn on the light!", "Nie zapalaj światła!", "¡No enciendas la luz!"),
                    ("I vant to be left alone!", "Zostaw mnie w spokoju, śmiertelniku!", "¡Quiero que me dejen en paz!")
                }
            },
            new Character
            {
                Name = "Professor Oops", Picture = "Potion", Frame = "frame_teal", Banner = "cbn_mint", Back = "cb_bubbles", NameStyle = "name_ice",
                Burn = FxStyle.Abduction, Win = CelebrationStyle.PaintBomb, Level = 22,
                Triggers = When.OwnPlay, Chance = 0.9, Delay = 0.3f, Moves = Wobble.Jitter,
                Says = new[] { Reactions.Oops, Character.Quirk, Reactions.Oops, Character.Quirk2 },
                Lines = new[]
                {
                    ("My maths says I can't lose. Probably.", "Z obliczeń wynika, że wygram. Chyba.", "Según mis cálculos, gano. Creo."),
                    ("Eureka! And sorry about the table.", "Eureka! I przepraszam za stół.", "¡Eureka! Y perdón por la mesa."),
                    ("That was meant to be a potion.", "To miał być eliksir.", "Eso iba a ser una poción."),
                    ("I may have dropped a decimal point.", "Chyba zgubiłem przecinek.", "Creo que se me cayó una coma."),
                    ("That wasn't in my calculations!", "Tego nie było w obliczeniach!", "¡Eso no estaba en mis cálculos!"),
                    ("The science checks out!", "Nauka się zgadza!", "¡La ciencia no falla!"),
                    ("Back to the drawing board.", "Wracam do laboratorium.", "Vuelta a la pizarra."),
                    ("Nobody touch the green bottle.", "Nie ruszajcie zielonej butelki.", "Que nadie toque la botella verde."),
                    ("Was that the right card?", "Czy to była dobra karta?", "¿Era esa la carta correcta?"),
                    ("Interesting. Very wrong, but interesting.", "Ciekawe. Zupełnie źle, ale ciekawe.", "Interesante. Muy mal, pero interesante."),
                    ("Careful! I'm extremely explosive!", "Ostrożnie! Łatwo wybucham!", "¡Cuidado! ¡Soy muy explosivo!")
                }
            },
            new Character
            {
                Name = "Captain Crumbs", Picture = "Pirate Cookie", Frame = "frame_rope", Banner = "cbn_waves", Back = "cb_tartan", NameStyle = "name_gold",
                Burn = FxStyle.GoldRush, Win = CelebrationStyle.CoinShower, Level = 17,
                Triggers = When.OthersBurn | When.OthersPickUp | When.OthersSkip, Chance = 0.65, Delay = 0.5f, Moves = Wobble.Sway,
                Says = new[] { Character.Quirk, Character.Quirk2 },
                Lines = new[]
                {
                    ("Ahoy! Who brought the biscuits?", "Ahoj! Kto przyniósł ciastka?", "¡Ah del barco! ¿Y las galletas?"),
                    ("Fire the cannons!", "Ognia z dział!", "¡Fuego los cañones!"),
                    ("Burnt to a crisp. Delicious.", "Przypalone na chrupko. Pycha.", "Bien tostado. Delicioso."),
                    ("More loot for the ship!", "Więcej łupów na statek!", "¡Más botín para el barco!"),
                    ("Arr, I was chewing anyway.", "Arr, i tak miałem pełne usta.", "Arr, estaba masticando."),
                    ("The treasure's mine! And the snacks!", "Skarb jest mój! I przekąski!", "¡El tesoro es mío! ¡Y la merienda!"),
                    ("Abandon ship! Save the biscuits!", "Opuścić statek! Ratować ciastka!", "¡Abandonad el barco! ¡Salvad las galletas!"),
                    ("There be crumbs in me cards.", "Mam okruchy w kartach.", "Hay migas en mis cartas."),
                    ("Walk the plank!", "Na deskę z tobą!", "¡Por la borda!"),
                    ("Yarr! Dunk 'em in tea!", "Arr! Zamoczyć w herbacie!", "¡Arr! ¡A mojarlos en té!"),
                    ("Stop it, I'm crumbling!", "Przestań, kruszę się!", "¡Para, que me desmigajo!")
                }
            },
            new Character
            {
                Name = "Disco Dave", Picture = "Disco Ball", Frame = "frame_rainbow_spin", Banner = "cbn_anim_glitter", Back = "cb_anim_glitter", NameStyle = "name_neon",
                Burn = FxStyle.Crescendo, Win = CelebrationStyle.Melody, Level = 27,
                Triggers = When.OthersBurn | When.OthersPlay | When.OwnPlay, Chance = 0.6, Delay = 0.3f, Moves = Wobble.Spin,
                Says = new[] { Character.Quirk, Character.Quirk2, Character.Quirk },
                Lines = new[]
                {
                    ("Who's ready to boogie?", "Kto gotowy na tańce?", "¿Quién quiere bailar?"),
                    ("The dance floor's on fire!", "Parkiet płonie!", "¡La pista está que arde!"),
                    ("Hot moves, hot cards!", "Gorące ruchy, gorące karty!", "¡Pasos y cartas de fuego!"),
                    ("That's a lot of dance partners.", "Sporo tych partnerów do tańca.", "Cuántas parejas de baile."),
                    ("Fine, I'll do a solo.", "Dobra, zatańczę solo.", "Vale, haré un solo."),
                    ("Disco is back, baby!", "Disco wróciło!", "¡La música disco ha vuelto!"),
                    ("My platform shoes let me down.", "Zawiodły mnie buty na koturnach.", "Me fallaron las plataformas."),
                    ("Does this table spin?", "Czy ten stół się kręci?", "¿Esta mesa gira?"),
                    ("Boogie!", "Tańczymy!", "¡A bailar!"),
                    ("Shake it!", "Ruszaj się!", "¡Muévelo!"),
                    ("Hey! Watch the sparkle!", "Hej! Uważaj na błysk!", "¡Eh! ¡Cuidado con el brillo!")
                }
            },
            new Character
            {
                Name = "Zen Ben", Picture = "Zen Panda", Frame = "frame_mint", Banner = "cbn_clouds", Back = "cb_clouds", NameStyle = "name_plain",
                Burn = FxStyle.Gale, Win = CelebrationStyle.HealingBloom, Level = 29,
                Triggers = When.SomeoneTalks | When.OthersPickUp, Chance = 0.7, Delay = 2.2f, Moves = Wobble.Float,
                Says = new[] { Character.Quirk, Reactions.Respect, Character.Quirk2, Character.Quirk },
                Lines = new[]
                {
                    ("Breathe in. Breathe out. Shuffle.", "Wdech. Wydech. Tasowanie.", "Inspira. Espira. Baraja."),
                    ("The pile was never really there.", "Stosu tak naprawdę nie było.", "El montón nunca existió."),
                    ("Ashes today, peace tomorrow.", "Dziś popiół, jutro spokój.", "Hoy cenizas, mañana paz."),
                    ("The pile chose me. I accept it.", "Stos mnie wybrał. Przyjmuję to.", "El montón me eligió. Lo acepto."),
                    ("Stillness is also a move.", "Bezruch to też ruch.", "La quietud también es una jugada."),
                    ("I won by not wanting to. Much.", "Wygrałem, bo nie chciałem. Za bardzo.", "Gané por no querer. Mucho."),
                    ("Last is just first, backwards.", "Ostatni to pierwszy od końca.", "El último es el primero al revés."),
                    ("Be the card.", "Bądź kartą.", "Sé la carta."),
                    ("Ommmmmm...", "Ommmmmm...", "Ommmmmm..."),
                    ("You are the pile. The pile is you.", "Ty jesteś stosem. Stos jest tobą.", "Tú eres el montón. El montón eres tú."),
                    ("I feel your finger. I forgive it.", "Czuję twój palec. Wybaczam mu.", "Siento tu dedo. Lo perdono.")
                }
            },
            new Character
            {
                Name = "Moody Trudy", Picture = "Grumpy Cloud", Frame = "frame_storm", Banner = "cbn_thunder", Back = "cb_thunder", NameStyle = "name_plain",
                Burn = FxStyle.Thunderstrike, Win = CelebrationStyle.Thunderclap, Level = 19,
                Triggers = When.OthersBurn | When.OthersSkip | When.OthersPlay | When.SomeoneTalks, Chance = 0.5, Delay = 0.9f, Moves = Wobble.Sulk,
                Says = new[] { Character.Quirk, Reactions.NotAgain, Character.Quirk2 },
                Lines = new[]
                {
                    ("Let's get this over with.", "Miejmy to już za sobą.", "Acabemos con esto."),
                    ("Good. I hated that pile.", "Dobrze. Nie cierpiałam tego stosu.", "Bien. Odiaba ese montón."),
                    ("Whatever. It had it coming.", "Wszystko jedno. Należało mu się.", "Me da igual. Se lo merecía."),
                    ("Typical. Just typical.", "Typowe. Po prostu typowe.", "Típico. Muy típico."),
                    ("Fine. I didn't want a go anyway.", "Dobra. I tak nie chciałam grać.", "Vale. Tampoco quería jugar."),
                    ("I won. Don't make a fuss.", "Wygrałam. Bez sensacji.", "He ganado. Sin escándalos."),
                    ("Of course. Story of my life.", "Oczywiście. Całe moje życie.", "Cómo no. La historia de mi vida."),
                    ("Is it over yet?", "Czy to już koniec?", "¿Ya se ha acabado?"),
                    ("Wow. So impressed.", "Wow. Normalnie szok.", "Vaya. Qué emoción."),
                    ("Great. More fun. My favourite.", "Super. Więcej zabawy. Uwielbiam.", "Genial. Más diversión. Me encanta."),
                    ("Do that again and I'll rain on you.", "Zrób to znowu, a lunie na ciebie.", "Hazlo otra vez y te lluevo encima.")
                }
            },
            new Character
            {
                Name = "Robo Rob", Picture = "Robot", Frame = "frame_silver_dashes", Banner = "cbn_carbon", Back = "cb_circuit", NameStyle = "name_ice",
                Burn = FxStyle.Overload, Win = CelebrationStyle.NeonSurge, Level = 42,
                Triggers = When.SomeoneTalks | When.OthersPickUp, Chance = 0.9, Delay = 0.7f, Moves = Wobble.Click,
                Says = new[] { Character.Echo, Character.Echo, Character.Quirk, Character.Quirk2 },
                Lines = new[]
                {
                    ("Beep. Friendship mode: on.", "Bip. Tryb przyjaźni: włączony.", "Bip. Modo amistad: activado."),
                    ("Pile deleted.", "Stos usunięty.", "Montón eliminado."),
                    ("Overheating. Worth it.", "Przegrzanie. Warto było.", "Sobrecalentado. Valió la pena."),
                    ("Error: too many cards.", "Błąd: za dużo kart.", "Error: demasiadas cartas."),
                    ("Please wait. Loading feelings...", "Proszę czekać. Ładowanie uczuć...", "Espera. Cargando sentimientos..."),
                    ("Winning is not a bug. It's a feature.", "Wygrana to nie błąd. To funkcja.", "Ganar no es un fallo. Es una función."),
                    ("Try turning me off and on again.", "Spróbuj mnie wyłączyć i włączyć.", "Prueba a apagarme y encenderme."),
                    ("I am definitely a human.", "Na pewno jestem człowiekiem.", "Soy humano, sin duda."),
                    ("Copying human. Beep.", "Kopiuję człowieka. Bip.", "Copiando a humano. Bip."),
                    ("Does not compute.", "Nie rozumiem polecenia.", "Eso no me cuadra."),
                    ("That is not the power button.", "To nie jest przycisk zasilania.", "Ese no es el botón de encendido.")
                }
            },
            new Character
            {
                Name = "Lil Pickle", Picture = "Pickle", Frame = "frame_forest", Banner = "cbn_camo", Back = "cb_camo", NameStyle = "name_gold",
                Burn = FxStyle.Biohazard, Win = CelebrationStyle.ToxicBloom, Level = 8,
                Triggers = When.OwnPlay | When.OthersPickUp, Chance = 0.7, Delay = 0.4f, Moves = Wobble.Hop,
                Says = new[] { Reactions.MyTurn, Character.Quirk, Character.Quirk2 },
                Lines = new[]
                {
                    ("Small pickle. Big dill.", "Mały ogórek. Wielka sprawa.", "Pepinillo pequeño. Gran ego."),
                    ("Don't mess with the pickle!", "Nie zadzieraj z ogórkiem!", "¡No te metas con el pepinillo!"),
                    ("Crunch time!", "Czas chrupania!", "¡Hora de crujir!"),
                    ("Now I'm in a right pickle.", "No to wpadłem w niezły słoik.", "En menudo bote me he metido."),
                    ("Hey! I'm down here!", "Hej! Tu na dole!", "¡Eh! ¡Estoy aquí abajo!"),
                    ("I relish this moment!", "Delektuję się tą chwilą!", "¡Saboreo este momento!"),
                    ("Well, that's sour.", "No, to jest kwaśne.", "Vaya, qué agrio."),
                    ("Nobody put me in a burger.", "Tylko nie do burgera.", "Que nadie me meta en una hamburguesa."),
                    ("Kind of a big dill.", "Gruby ze mnie ogór.", "Soy el rey del bote."),
                    ("Do you even crunch?", "A ty w ogóle chrupiesz?", "¿Tú crujes o qué?"),
                    ("Hands off the crunchy one!", "Łapy precz od chrupkiego!", "¡Las manos quietas, que crujo!")
                }
            },

            // The Shedhead regulars. Lines are numbered for online games, so anyone new goes after them.
            new Character
            {
                Name = "Shedley", Picture = "Shedley", Frame = "frame_forest", Banner = "cbn_forest", Back = "cb_solid_forest", NameStyle = "name_gold",
                Burn = FxStyle.FullBloom, Win = CelebrationStyle.GardenParty, Level = 50,
                Triggers = When.OthersBurn | When.OthersPickUp, Chance = 0.6, Delay = 0.7f, Moves = Wobble.Shake, Voice = Sfx.Creak,
                Says = new[] { Character.Quirk, Character.Quirk2 },
                Lines = English("Door's open! Wipe your feet.", "Not near the shed! NOT NEAR THE SHED!", "Is it bonfire season already?", "I've got shelves for that.", "Left out in the garden again.",
                    "Top of the garden!", "I'm a shed. It was always going to be me.", "I'm full of useful things. Somewhere.", "Creeeeak.", "There's always room in me, you know.", "Mind the hinges!")
            },
            new Character
            {
                Name = "Moult", Picture = "Moult", Frame = "frame_copper", Banner = "cbn_paws", Back = "cb_paws", NameStyle = "name_plain",
                Burn = FxStyle.Gale, Win = CelebrationStyle.GaleForce, Level = 24,
                Triggers = When.OthersPickUp | When.OthersSkip, Chance = 0.6, Delay = 0.6f, Moves = Wobble.Jitter, Voice = Sfx.Growl,
                Says = new[] { Character.Quirk, Character.Quirk2 },
                Lines = English("Sorry about the hair. It gets everywhere.", "Is that singed fur I can smell?", "Burn it before I shed on it.", "They'll stick to me anyway.", "Fine. I'll sit here and shed.",
                    "I won! Hair-raising stuff!", "Hair today, Shedhead tomorrow.", "Has anyone got a lint roller?", "Achoo! Sorry. My own fluff.", "More cards for you, more hair for everyone.", "Ooh, left a bit. That's the itch.")
            },
            new Character
            {
                Name = "Cinder", Picture = "Cinder", Frame = "frame_fire_ring", Banner = "cbn_flames", Back = "cb_anim_flames", NameStyle = "name_fire",
                Burn = FxStyle.Inferno, Win = CelebrationStyle.Firestorm, Level = 66,
                Triggers = When.OthersBurn | When.OthersPlay, Chance = 0.7, Delay = 0.3f, Moves = Wobble.Grow, Voice = Sfx.Sizzle,
                Says = new[] { Character.Quirk, Reactions.Emoji(Reactions.Fire), Character.Quirk2 },
                Lines = English("Evening! Who's lighting the pile?", "Now THAT is a proper burn!", "Warm enough for you?", "More fuel for me.", "Careful. I've got a short fuse.",
                    "Too hot to handle!", "Well. I've gone right out.", "Is it me, or is it hot in here?", "Ooh, burn it! Burn it again!", "I'd have burnt that.", "Ow! Well, ow for you.")
            },
            new Character
            {
                Name = "Slip", Picture = "Slip", Frame = "frame_emerald", Banner = "cbn_mint", Back = "cb_chevron", NameStyle = "name_royal",
                Burn = FxStyle.DragonBite, Win = CelebrationStyle.ToxicBloom, Level = 37,
                Triggers = When.OthersPickUp | When.SomeoneTalks, Chance = 0.55, Delay = 0.8f, Moves = Wobble.Sway, Voice = Sfx.Hiss,
                Says = new[] { Character.Quirk2, Character.Quirk },
                Lines = English("Sssso pleasssed to meet you.", "Ssssmoking!", "That pile had to ssssslither off.", "I'll jusssst swallow them whole.", "Ssssskipped? How rude.",
                    "Sssslipped right past you!", "I've shed my skin, but not my cards.", "Ignore the old skin. New one's underneath.", "Hisssss-terical.", "That'sss a lot of cards.", "Sssstop that!")
            },
            new Character
            {
                Name = "Pip", Picture = "Pip", Frame = "frame_royal_studs", Banner = "cbn_polka", Back = "cb_harlequin", NameStyle = "name_royal",
                Burn = FxStyle.Confetti, Win = CelebrationStyle.Confetti, Level = 45,
                Triggers = When.OthersBurn | When.OthersSkip | When.OthersPlay, Chance = 0.6, Delay = 0.4f, Moves = Wobble.Spin, Voice = Sfx.Bells,
                Says = new[] { Character.Quirk, Reactions.Emoji(Reactions.Laughing), Character.Quirk2 },
                Lines = English("Roll up, roll up! Jokers welcome!", "Ta-da! Where did it go?", "My best trick yet!", "Nobody look. I'm juggling.", "Very funny. That's MY job.",
                    "And for my next trick, I win!", "The joke's on me. Literally.", "Why did the card cross the table?", "Ha! Do that one again!", "You'd make a lovely clown.", "Boing! That's my nose.")
            },
            new Character
            {
                Name = "Toastie", Picture = "Toastie", Frame = "frame_amber", Banner = "cbn_sunset", Back = "cb_honeycomb", NameStyle = "name_gold",
                Burn = FxStyle.FlamingPan, Win = CelebrationStyle.ChefsSpecial, Level = 21,
                Triggers = When.OthersBurn | When.OthersPickUp, Chance = 0.65, Delay = 0.5f, Moves = Wobble.Hop, Voice = Sfx.Toaster,
                Says = new[] { Character.Quirk, Character.Quirk2 },
                Lines = English("Morning! Who's hungry?", "Perfectly toasted!", "Bit burnt. That's how I like it.", "I'll stack them like slices.", "I was just about to pop up!",
                    "I'm the best thing since sliced me!", "I'm toast.", "Butter me up and I might go easy.", "Who turned it up to six?", "That's a full rack of toast.", "Careful, I'm still warm!")
            },
            new Character
            {
                Name = "Potts", Picture = "Potts", Frame = "frame_sunset", Banner = "cbn_chevron", Back = "cb_argyle", NameStyle = "name_plain",
                Burn = FxStyle.Quickdraw, Win = CelebrationStyle.Hoedown, Level = 33,
                Triggers = When.OthersSkip | When.OthersPlay, Chance = 0.55, Delay = 0.9f, Moves = Wobble.Nod, Voice = Sfx.Boing,
                Says = new[] { Character.Quirk, Character.Quirk2 },
                Lines = English("Hug, anyone? No? Every time.", "I like it hot.", "Feels just like home.", "They'll stay put. I've got spikes.", "That stung. And I'd know.",
                    "Looking sharp, feeling sharp!", "I'm not bitter. Just prickly.", "I only need watering once a month.", "Ooh, prickly!", "That one's got a point.", "I did warn you.")
            },
            new Character
            {
                Name = "Nettie", Picture = "Nettie", Frame = "frame_amethyst", Banner = "cbn_lilac_stars", Back = "cb_mystic", NameStyle = "name_neon",
                Burn = FxStyle.ShadowVeil, Win = CelebrationStyle.SmokeBomb, Level = 58,
                Triggers = When.OthersPickUp | When.OthersSkip, Chance = 0.6, Delay = 0.8f, Moves = Wobble.Float, Voice = Sfx.Pluck,
                Says = new[] { Character.Quirk, Character.Quirk2 },
                Lines = English("Come in, come in! Mind the web.", "My web! I'd only just finished it!", "Cobwebs and all. Lovely.", "Eight legs. Easy to carry.", "I'll knit while I wait.",
                    "Wrapped that up nicely!", "I've got myself in a right tangle.", "I could hold eight hands at once. I don't.", "Caught you!", "Stuck with those, are we?", "Hee hee! Not the back legs!")
            },
        };

        private static (string en, string pl, string es)[] English(params string[] lines) => Array.ConvertAll(lines, line => (line, "", ""));

        // The character with this name, or null.
        public static Character Find(string name) => On ? Array.Find(All, c => c.Name == name) : null;

        // Something they'd come out with; heard is what was just said (or -1).
        public static int Say(Character c, int turn, int heard = -1)
        {
            int say = c.Says[(turn % c.Says.Length + c.Says.Length) % c.Says.Length];
            if (say == Character.Echo) say = heard >= 0 ? heard : Character.Quirk2;
            return say >= 0 ? say : LineIndex(c, say == Character.Quirk ? Moment.Quirk : Moment.Quirk2);
        }

        // Numbered after the phrases and emojis in Reactions, so lines can be sent online too.
        public static int LineCount => All.Length * Moments;
        public static int LineIndex(Character c, Moment m) => Reactions.Count + Array.IndexOf(All, c) * Moments + (int)m;
        public static string Line(int index)
        {
            int at = index - Reactions.Count;
            return at < 0 || at >= LineCount ? "" : All[at / Moments].Lines[at % Moments].en;
        }

        // Some are characters (always at least one), the rest everyday names. The regulars turn up twice as often.
        public static void Mix(string[] names, Random rng, ICollection<string> taken, double share = 0.5)
        {
            if (!On || names.Length == 0) return;
            var cast = new List<string>();
            foreach (var c in All)
                for (int copies = Array.IndexOf(CharacterArt.Cast, c.Picture) >= 0 ? 2 : 1; copies > 0 && !taken.Contains(c.Name); copies--) cast.Add(c.Name);
            int sure = rng.Next(names.Length);
            for (int i = 0; i < names.Length && cast.Count > 0; i++)
            {
                if (i != sure && rng.NextDouble() >= share) continue;
                names[i] = cast[rng.Next(cast.Count)];
                cast.Remove(names[i]);
                cast.Remove(names[i]);
            }
        }
    }
}
