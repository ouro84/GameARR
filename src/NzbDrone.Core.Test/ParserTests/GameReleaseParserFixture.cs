using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Test.ParserTests
{
    // Titles returned by a real indexer on 2026-12-29, except in the tests marked "not measured"
    [TestFixture]
    public class GameReleaseParserFixture
    {
        private const int Console = 1000;
        private const int Pc = 4000;
        private const int Mac = 4030;
        private const int PcGames = 4050;

        [TestCase("[SWITCH] Hollow.Knight (v1.4.3.2) [EUR - MULTI] XCI", "Hollow Knight")]
        [TestCase("[SWITCH] Agatha Christie Le Crime de l'Orient Express (update v1.3.12) [US-MULTI] NSP", "Agatha Christie Le Crime de l'Orient Express")]
        [TestCase("[SWITCH] The.Legend.of.Zelda.Echoes.of Wisdom [EUR - MULTi] XCI -MBC", "The Legend of Zelda Echoes of Wisdom")]
        [TestCase("[Switch] Super Smash Bros Ultimate V13.0.1 Incl. all Dlcs [EUR - MULTi] XCi - CLC", "Super Smash Bros Ultimate")]
        [TestCase("[Switch] Hollow.Knight.Silksong.Base + Update.(V1.0.29354).[EU - MULTI] NSP-NoTAG", "Hollow Knight Silksong")]
        [TestCase("[Switch] Demon Slayer -Kimetsu no Yaiba- The Hinokami Chronicles 2 v1.11 + 5DLC [US Multi] NSP", "Demon Slayer -Kimetsu no Yaiba- The Hinokami Chronicles 2")]
        [TestCase("[Switch] Hadean_Tactics_NSW-VENOM [EU-MULTi] NSP", "Hadean Tactics")]
        [TestCase("[Switch] HELLBOUND_INC_NSW-BREWS [EU-MULTi] NSP", "HELLBOUND INC")]
        [TestCase("[Switch] KEMCO_RPG_Selection_Vol.13_NSW-HR [JAP-MULTi] XCI", "KEMCO RPG Selection Vol 13")]
        [TestCase("[Switch]Darksiders.Warmastered.Edition.V1.0.0[EUR-FR]-XCi", "Darksiders Warmastered Edition")]
        [TestCase("[NGC] Super Smash Bros. Melee (v1.02) [US - EN] ISO", "Super Smash Bros. Melee")]
        [TestCase("[PS2] Jak II : Hors la loi [EUR-MULTI] ISO", "Jak II : Hors la loi")]
        [TestCase("[PS3] Final Fantasy XIII (MRTC00003) [EU-MULTI] ISO", "Final Fantasy XIII")]
        [TestCase("[PS4] Final Fantasy X/X-2 HD Remaster (v01.01) 4.55+ [EU - MULTI] PKG - CUSA01244", "Final Fantasy X/X-2 HD Remaster")]
        [TestCase("7.Days.To.Die.V3.5.0-RUNE", "7 Days To Die")]
        [TestCase("Supraland-PLAZA", "Supraland")]
        [TestCase("Always With You (+ Bonus OST)-[FitGirl Repack]", "Always With You")]
        [TestCase("Final Fantasy III (3D Remake) (v1.0) [GOG]", "Final Fantasy III (3D Remake)")]
        [TestCase("Final Fantasy X/X-2: HD Remaster (MULTi8) [FitGirl Repack]", "Final Fantasy X/X-2: HD Remaster")]
        [TestCase("Final Fantasy XV Windows Edition - v1261414 + All DLCs + Multiplayer [FitGirl Repack]", "Final Fantasy XV Windows Edition")]
        [TestCase("Hatsune Miku: Project DIVA Mega Mix+: VIP Edition (v1.04 + 2 DLCs)-[FitGirl Repack]", "Hatsune Miku: Project DIVA Mega Mix+: VIP Edition")]
        [TestCase("Maseylia: Echoes of the Past (Build 27448918)-[FitGirl Repack]", "Maseylia: Echoes of the Past")]
        [TestCase("Songs of Silence: Complete Edition, v1.6.0-d.9224 + 10 DLCs/Bonuses [FitGirl Repack]", "Songs of Silence: Complete Edition")]
        [TestCase("The.Legend.of.Zelda.Breath.of.the.Wild-ElAmigos [RECOMPILED]", "The Legend of Zelda Breath of the Wild")]
        public void should_parse_game_title(string releaseTitle, string expected)
        {
            GameReleaseParser.Parse(releaseTitle).GameTitle.Should().Be(expected);
        }

        [TestCase("[Switch] Octopath Traveler 0 v1.02 [US EN] XCI NSP", "Octopath Traveler 0")]
        [TestCase("Final.Fantasy.IX.1.0.(Build85797).[GOG]", "Final Fantasy IX 1.0")]
        [TestCase("[SWITCH 2] Cyberpunk.2077.Ultimate.Edition.(v6.0.0 & DLC) [EU-MULTi] [NUP]", "Cyberpunk 2077 Ultimate Edition")]
        [TestCase("[Switch] Jackbox.Mega.Pack.(4-11).v1.0 [US] NSP", "Jackbox Mega Pack (4-11)")]
        [TestCase("[PS3] Dragon.Ball.Z.Budokai.HD.Collection [PAL-MULTI] ISO", "Dragon Ball Z Budokai HD Collection")]
        [TestCase("[Switch] Portal collection cubique v1.0.3 [EUR - MULTi] XCI", "Portal collection cubique")]
        [TestCase("[PS4] Final Fantasy XV Day One Edition (v1.30) 7.51+ [EU - MULTI] [CUSA01615] [PKG]", "Final Fantasy XV Day One Edition")]
        public void should_keep_numbers_and_words_that_belong_to_the_game_title(string releaseTitle, string expected)
        {
            var result = GameReleaseParser.Parse(releaseTitle);

            result.GameTitle.Should().Be(expected);
            result.HasMultipleGames.Should().BeFalse();
        }

        // Not measured: no title of the sample uses these words this way
        [TestCase("Windows.Update.Simulator-GROUP", "Windows Update Simulator")]
        [TestCase("DLC.Quest-GROUP", "DLC Quest")]
        public void should_keep_content_words_that_belong_to_the_game_title(string releaseTitle, string expected)
        {
            var result = GameReleaseParser.Parse(releaseTitle);

            result.GameTitle.Should().Be(expected);
            result.Contents.Should().Equal(ContentType.BaseGame);
        }

        [TestCase("[SWITCH] Dispatch v1.0.0 [EU - MULTI] NSP", "switch")]
        [TestCase("[Switch].Lost.In.Random.(Incl Update v1.0.1).[EU MULTI].NSP", "switch")]
        [TestCase("[SWITCH 2] Pokemon.Pokopia.(v3.0.0) [EU-MULTi] [NUP]", "switch2")]
        [TestCase("[NGC] Zelda.Twilight.Pincess [EU MULTI] RVZ", "gamecube")]
        [TestCase("[GameCube] [FULLSET] ALL GAMES RELEASED 2001-2008 [US] [MULTI] ZIP", "gamecube")]
        [TestCase("[Wii] The.Legend.of.Zelda.Skyward.Sword [EUR - MULTI] WBFS", "wii")]
        [TestCase("[Wiiu] The.Legend.Of.Zelda.Breath.Of.The.Wild.v1.5.0.IncDLC [EU - MULTi] WUA", "wiiu")]
        [TestCase("[N64] The Legend Of Zelda The Sealed Palace (V1.0) [US EN] N64", "n64")]
        [TestCase("[NDS] [FULLSET] Nintendo DS [EU MULTI] NDS", "ds")]
        [TestCase("[3DS] Fire Emblem Fates Special Edition [EU - MULTI] CIA", "3ds")]
        [TestCase("[PS1]Final Fantasy VII [EUR-EN] BIN", "ps1")]
        [TestCase("[PS2] Black [EU-MULTI] ISO", "ps2")]
        [TestCase("[PS3]Final.Fantasy.XIII.[EUR-AN] [JB Folder]", "ps3")]
        [TestCase("[PSP] FIFA 14 v1.00 [US - FR] CSO", "psp")]
        [TestCase("[PS4] Elden Ring (v1.26) 9.03+ [EU - MULTI] [CUSA18723] [PKG]", "ps4")]
        [TestCase("[PS5] Hollow.Knight.v1.000.002 [EU - MULTI] FFPFSC", "ps5")]
        [TestCase("[XBOX360] Afro Samurai v1.0 [PAL-MULTI] ISO", "xbox360")]
        public void should_parse_console_platform_from_label(string releaseTitle, string expected)
        {
            GameReleaseParser.Parse(releaseTitle, [Console]).PlatformKey.Should().Be(expected);
        }

        [Test]
        public void should_parse_pc_from_category()
        {
            GameReleaseParser.Parse("Duckload-TENOKE", [Pc, 104050]).PlatformKey.Should().Be("pc");
            GameReleaseParser.Parse("Duckload-TENOKE", [Console]).PlatformKey.Should().BeNull();
            GameReleaseParser.Parse("Duckload-TENOKE").PlatformKey.Should().BeNull();
        }

        [TestCase("Bridge.To.Another.World.La.Malediction.de.L.Hiver.EC.(v1.0)-[WIN FR] [PREACTIVATED]")]
        [TestCase("RoadOut (v1.2.15.0) [WIN X64 MULTI] [GOG]")]
        [TestCase("Bathroom.Planner.3D.v0.1.3 [WIN x64 MULTi PREACTIVATED]")]
        [TestCase("ChessBase.27.Mega.Package.v27.0 [WINx64 MULTI KEYGEN]")]
        public void should_parse_pc_from_name(string releaseTitle)
        {
            GameReleaseParser.Parse(releaseTitle).PlatformKey.Should().Be("pc");
        }

        [Test]
        public void should_not_read_a_switch_port_to_pc_as_a_switch_release()
        {
            var result = GameReleaseParser.Parse("The.Legend.of.Zelda.Echoes.of.Wisdom.v1.0.1.NSW.for.PC.REPACK-KaOs", [Pc]);

            result.PlatformKey.Should().Be("pc");
            result.ReleaseGroup.Should().Be("KaOs");
        }

        [Test]
        public void should_have_unknown_platform_when_label_is_unknown()
        {
            var releaseTitle = "[ANDROID] Final.Fantasy.VII.EVER.CRISIS.v4.0.10.MULTI [XAPK]";

            GameReleaseParser.Parse(releaseTitle, [4060]).PlatformKey.Should().BeNull();
            GameReleaseParser.Parse(releaseTitle, [Pc]).PlatformKey.Should().BeNull();
        }

        [TestCase("[SWITCH] The House of Da Vinci  [US-MULTI] NSP", new[] { Region.Usa }, new string[0], true)]
        [TestCase("[3DS] Legend Of Zelda The Majora's Mask 3D  v1 [EU MULTI] 3DS", new[] { Region.Europe }, new string[0], true)]
        [TestCase("[SWITCH] Monopoly.Pour.Nintendo.Switch (v1.0.5) [MULTI EU] XCI-CLC", new[] { Region.Europe }, new string[0], true)]
        [TestCase("[SWITCH] Stranger.Things.3.The.Game.V1.0 [EU/JP/US MULTI] NSP", new[] { Region.Europe, Region.Japan, Region.Usa }, new string[0], true)]
        [TestCase("[SWITCH] Pikmin.4.Update.v2.0.0 [EU-US-JP-HK - MULTi] NSP", new[] { Region.Europe, Region.Usa, Region.Japan, Region.Unknown }, new string[0], true)]
        [TestCase("[Switch] Professeur.Layton.et.le.Nouveau.Monde.a.vapeur_(v1.0.1)-NX [JP ALL - MULTi] XCI", new[] { Region.Japan }, new string[0], true)]
        [TestCase("[Switch] Tales of Xillia Remaster (v1.01) [JP EN] NSP", new[] { Region.Japan }, new[] { "English" }, false)]
        [TestCase("[Switch] Jackbox.Mega.Pack.(4-11).v1.0 [US] NSP", new[] { Region.Usa }, new string[0], false)]
        [TestCase("[NGC] The.Legend.Of.Zelda.The.Wind.Waker [PAL - MULTI] ISO", new[] { Region.Europe }, new string[0], true)]
        [TestCase("[PS2][FULLSET] ALL GAMES RELEASED - Partie 2 [M-Z][NTSC-EN] 7z", new[] { Region.Unknown }, new[] { "English" }, false)]
        [TestCase("[PS1]Final.Fantasy.Tactics.1997.[ENG].BIN", new Region[0], new[] { "English" }, false)]
        [TestCase("Hollow Knight v1.5.12620 [macOS Multi] [GOG]", new Region[0], new string[0], true)]
        [TestCase("Supraland-PLAZA", new Region[0], new string[0], false)]
        public void should_parse_regions_and_languages(string releaseTitle, Region[] regions, string[] languages, bool isMultiLanguage)
        {
            var result = GameReleaseParser.Parse(releaseTitle);

            result.Criteria.Regions.Should().Equal(regions);
            result.Criteria.Languages.Select(l => l.Name).Should().Equal(languages);
            result.Criteria.IsMultiLanguage.Should().Be(isMultiLanguage);
        }

        [TestCase("[PS2] Final Fantasy XII [EU-FR] ISO", new[] { Region.Europe })]
        [TestCase("Dark.Parables.Curse.of.Briar.Rose.EC.2016-[WIN FR] [PREACTIVATED]", new Region[0])]
        [TestCase("[PS2] Final Fantasy XII [FR] ISO", new Region[0], Description = "Not measured")]
        public void should_read_fr_as_a_language_after_a_region_or_alone(string releaseTitle, Region[] regions)
        {
            var result = GameReleaseParser.Parse(releaseTitle);

            result.Criteria.Regions.Should().Equal(regions);
            result.Criteria.Languages.Select(l => l.Name).Should().Equal("French");
        }

        [Test]
        public void should_read_fr_as_a_region_when_it_opens_a_list_of_regions()
        {
            var result = GameReleaseParser.Parse("[PS2][FULLSET] CleanFullSet 1G1R - Sony PlayStation 2 [FR-EUR-WOR-USA-AUS-JAP] MULTI] CHD");

            result.Criteria.Regions.Should().Equal(Region.France, Region.Europe, Region.World, Region.Usa, Region.Australia, Region.Japan);
            result.Criteria.Languages.Should().BeEmpty();
            result.Criteria.IsMultiLanguage.Should().BeTrue();
        }

        // Not measured: naming of the No-Intro and Redump sets
        [TestCase("[SNES] Chrono Trigger (USA)", "Chrono Trigger", Region.Usa)]
        [TestCase("[GBA] Metroid Fusion (Europe) (En,Fr,De)", "Metroid Fusion", Region.Europe)]
        public void should_parse_region_in_round_brackets(string releaseTitle, string gameTitle, Region region)
        {
            var result = GameReleaseParser.Parse(releaseTitle);

            result.GameTitle.Should().Be(gameTitle);
            result.Criteria.Regions.Should().Equal(region);
        }

        [TestCase("[Switch] Stray (v1.6.0) [EU MULTI] XCI", "XCI")]
        [TestCase("[SWITCH] The.Legend.Of.Zelda.Echoes.Of.Wisdom.2024.(V1.0.0).[EU-MULTI].NSP", "NSP")]
        [TestCase("[Switch] The legend of Heroes - Trails of cold steel II v1.0.5 +Patch [JP EN] XCI NSP", "XCI", "NSP")]
        [TestCase("[3DS] Legend Of Zelda The Ocarina Of Time 3D v1 [EU MULTI] 3DS", "3DS")]
        [TestCase("[3DS] Fire Emblem Fates Special Edition [EU - MULTI] CIA", "CIA")]
        [TestCase("[PS1]Final Fantasy VII [EUR-EN] BIN", "BIN/CUE")]
        [TestCase("[PS2] Dynasty.Warriors.5 [EU-MULTI] [IMG]", "IMG")]
        [TestCase("[PS2] [FULLSET] PAL [EU-MULTI] Redump (CHD) ZIP", "CHD")]
        [TestCase("[PS3]Final.Fantasy.XIII.[EUR-AN] [JB Folder]", "JB")]
        [TestCase("[PSP] Final Fantasy IX PSN v1.00-PsPGunz [EU-FR] PBP", "PBP")]
        [TestCase("[NGC] The Legend Of Zelda Collector's Edition [EU-MULTI] CISO", "CISO")]
        [TestCase("[PS5] Final Fantasy XVI (v01.003.004) [EU - MULTI] FPKG - PPSA10665", "FPKG")]
        [TestCase("[SWITCH] The House of Da Vinci  [US-MULTI] ISO", Description = "Not measured: ISO is not a Switch format")]
        [TestCase("[ANDROID] MOBIUS.FINAL.FANTASY.V2.1.105.MULTI [APK]")]
        public void should_parse_formats_of_the_platform(string releaseTitle, params string[] expected)
        {
            GameReleaseParser.Parse(releaseTitle).Criteria.Formats.Should().Equal(expected);
        }

        [TestCase("[PS2] [FULLSET] PAL [EU-MULTI] Redump (CHD) ZIP")]
        [TestCase("[PS2] Final Fantasy XII (Europe) [Redump] ISO", Description = "Not measured")]
        [TestCase("[SNES] Chrono Trigger (USA) (No-Intro)", Description = "Not measured")]
        [TestCase("[SNES] Chrono Trigger (USA) [!]", Description = "Not measured")]
        public void should_parse_verified_dump(string releaseTitle)
        {
            GameReleaseParser.Parse(releaseTitle).Criteria.IsVerifiedDump.Should().BeTrue();
        }

        [TestCase("[Switch] Stray (v1.6.0) [EU MULTI] XCI")]
        [TestCase("7.Days.To.Die.V3.5.0-RUNE")]
        [TestCase("[PS2] Oh No! Intro [EU] ISO", Description = "Not measured")]
        public void should_not_guess_that_a_dump_is_verified(string releaseTitle)
        {
            GameReleaseParser.Parse(releaseTitle).Criteria.IsVerifiedDump.Should().BeFalse();
        }

        [TestCase("[SWITCH] Balatro (v1.1.3.2024) [EU - MULTI] NSP", "1.1.3.2024")]
        [TestCase("[SWITCH] Wonderboy.dragon.s.trap (v1.0.3e) [EU - MULTI] NSP", "1.0.3e")]
        [TestCase("[SWITCH] Isoland (v0) [US-MULTI] NSP", "0")]
        [TestCase("[SWITCH] Bayonetta 3 Update 1.2.0 (v131072) [EU - MULTi] NSP", "1.2.0")]
        [TestCase("[Switch] FINAL_FANTASY_RESONANCE_Update_v1.0.2_NSW-VENOM [EU - MULTi] NSP", "1.0.2")]
        [TestCase("[Switch] Terminator.2D.NO.FATE (Incl Update 1.03) [EUR - MULTI] NSP", "1.03")]
        [TestCase("[Switch] Shin Megami Tensei V V1.02 + 9DLC [EU Multi] NSP", "1.02")]
        [TestCase("[PS4] Grand Theft Auto V (v1.57 + DLC) Fw5.05+ [EU - MULTI] -[CUSA00411] [PKG]", "1.57")]
        [TestCase("[PS5] Clair Obscur: Expedition 33 (v01.500.600) BackPort [EU - MULTI] FPKG - PPSA17599", "01.500.600")]
        [TestCase("Final Fantasy VII Remake Intergrade (v.1.005) [LinuxRuleZ] [Linux MULTI PORTABLE] [PREACTIVATED]", "1.005")]
        [TestCase("Maseylia: Echoes of the Past (Build 27448918)-[FitGirl Repack]", "27448918")]
        [TestCase("Secret.of.Mana.incl.Update.2.and.2DLC-Mephisto", "2")]
        [TestCase("[PS2] Gran Turismo 3 A-Spec [EU-MULTI] ISO", null)]
        [TestCase("Dungeon.Defenders.Awakened.Act.6-RUNE", null)]
        public void should_parse_version(string releaseTitle, string expected)
        {
            GameReleaseParser.Parse(releaseTitle).Version.Should().Be(expected);
        }

        [TestCase("FINAL.FANTASY.RESONANCE-voices38", "voices38")]
        [TestCase("JDM.Japanese.Drift.Master.v1.4.355-I_KnoW", "I_KnoW")]
        [TestCase("Cinema Simulator 2027 (v1.5)-[FitGirl Repack]", "FitGirl")]
        [TestCase("Mina The Hollower (v1.04.1478w) - ElEnemigos [WIN x64 MULTI PORTABLE] [PREACTIVATED]", "ElEnemigos")]
        [TestCase("The.Legend.of.Zelda.Links.Awakening.(v1.1.0.Port.v0.6.0)-ElAmigos.[RECOMPILED]", "ElAmigos")]
        [TestCase("[Switch] GT_Racing_Pro_NSW-SUXXORS [EU-MULTi] NSP", "SUXXORS")]
        [TestCase("Alien.Isolation.Linux-v1.0.8-ACTiVATED", "ACTiVATED")]
        [TestCase("Subnautica 2 (v.0.10.1) [LinuxRuleZ] [Linux MULTI PORTABLE] [PREACTIVED]", "LinuxRuleZ")]
        [TestCase("Hex Of Steel (v.8.4.5 Patch 1) [LinuxRuleZ!] [Linux MULTI PORTABLE] [PREACTIVATED]", "LinuxRuleZ")]
        [TestCase("[SWITCH] Super.Smash.Bros.Ultimate.InclDlcs [EUR - MULTi] NSP -NUFAN", "NUFAN")]
        [TestCase("[SWITCH] Paper.Mario.La.Porte.Millenaire [EUR - MULTi] NSP -NOTAG", null)]
        [TestCase("[Switch]Darksiders.Warmastered.Edition.V1.0.0[EUR-FR]-XCi", null)]
        [TestCase("[PS4] Hollow Knight Voidheart Edition (v01.04) 5.05 BackPort [EU - MULTI] PKG - CUSA13285", null)]
        [TestCase("RoadOut (v1.2.15.0) [WIN X64 MULTI] [GOG]", null)]
        [TestCase("[PS2] Spider-Man [EU-MULTI] ISO", null, Description = "Not measured")]
        public void should_parse_release_group(string releaseTitle, string expected)
        {
            GameReleaseParser.Parse(releaseTitle).ReleaseGroup.Should().Be(expected);
        }

        [TestCase("[Switch] SpeedRunners [EU-MULTi] NSP", ContentType.BaseGame)]
        [TestCase("[SWITCH] The Room (Incl Update v1.1) [US-MULTI] NSP", ContentType.BaseGame, ContentType.Update)]
        [TestCase("[SWITCH] World of Final Fantasy Maxima (+Update v1.0.1) [US - MULTi] NSP", ContentType.BaseGame, ContentType.Update)]
        [TestCase("[SWITCH] Pokemon.Violet.InclDlcs [EUR - MULTi] NSP -NOTAG", ContentType.BaseGame, ContentType.Dlc)]
        [TestCase("[Switch] Valkyria Chronicles 4 V1.0.0 + 12DLC [EU Multi] NSP", ContentType.BaseGame, ContentType.Dlc)]
        [TestCase("[SWITCH] Hyrule Warriors Age Of Calamity (Incl update v1.13 & 4 DLC) [EUR MULTI] XCI", ContentType.BaseGame, ContentType.Update, ContentType.Dlc)]
        [TestCase("[SWITCH] A.Hat.in.Time.Incl.DLC.&.update.V1.0.4 [EU - MULTI] NSP", ContentType.BaseGame, ContentType.Update, ContentType.Dlc)]
        [TestCase("[SWITCH] Disney.Dreamlight.Valley.Update.v1.26.10-SUXXORS [EU-US-JP - MULTi] NSP", ContentType.Update)]
        [TestCase("Shin.Megami.Tensei.V.Vengeance.CRACKFIX-Natsue")]
        [TestCase("Second.Game.DLC-GROUP", ContentType.Dlc, Description = "Not measured")]
        public void should_parse_contents(string releaseTitle, params ContentType[] expected)
        {
            GameReleaseParser.Parse(releaseTitle).Contents.Should().Equal(expected);
        }

        [TestCase("[Switch].[PACK].MIG.Switch.MIG.Flash.Game.Collection.Pack.05.[EUR - MULTi].XCi")]
        [TestCase("[PS2][FULLSET] ALL GAMES RELEASED - Partie 1 [#-M][NTSC-EN] 7z")]
        [TestCase("[PS2] Sony.PlayStation.2.FULLSET [EU - MULTI] ISO")]
        [TestCase("[Switch] Pack.Atmosphere.v1.12.3.Hekate.6.5.6.And.Sigpatch.FW.23.6.0 [PACK]")]
        public void should_flag_release_with_multiple_games(string releaseTitle)
        {
            GameReleaseParser.Parse(releaseTitle).HasMultipleGames.Should().BeTrue();
        }

        [TestCase("[SWITCH] FINAL_FANTASY_IX_eShop_NSW-VENOM [EU - MULTI] NSP", "FINAL FANTASY IX")]
        [TestCase("[PSP] Final Fantasy IX PSN v1.00-PsPGunz [EU-FR] PBP", "Final Fantasy IX")]
        public void should_leave_the_name_of_the_store_out_of_the_game_title(string releaseTitle, string expected)
        {
            GameReleaseParser.Parse(releaseTitle).GameTitle.Should().Be(expected);
        }

        [Test]
        public void should_not_read_a_dlc_unlocker_as_the_base_game()
        {
            var result = GameReleaseParser.Parse("[Switch] FINAL_FANTASY_RESONANCE_DLC_Unlocker_NSW-VENOM [EU - MULTi] NSP");

            result.GameTitle.Should().Be("FINAL FANTASY RESONANCE");
            result.Contents.Should().Equal(ContentType.Dlc);
        }

        [Test]
        public void should_not_read_an_update_alone_as_the_base_game()
        {
            var result = GameReleaseParser.Parse("ProjectSam.Lineage.Strings.Pro.V1.1.1.UPDATE.ONLY.(KONTAKT)-NoTag [[WINx64][MACx64] EN Unlocked]", [Pc]);

            result.Contents.Should().Equal(ContentType.Update);
        }

        // Not measured: the sample has no item in this category, that the Newznab standard keeps for games
        [Test]
        public void should_parse_pc_from_games_category()
        {
            GameReleaseParser.Parse("Duckload-TENOKE", [4050]).PlatformKey.Should().Be("pc");
        }

        // The Mac and Linux titles were returned by a real indexer on 2027-01-01, under the category 4000 for the
        // games and 4010 for the software. Whatever the category, the name decides.
        [TestCase("Hollow Knight v1.5.12620 [macOS Multi] [GOG]", "Hollow Knight")]
        [TestCase("Hollow Knight: Silksong (v1.0.30000) [macOS Multi] [DRM free]", "Hollow Knight: Silksong")]
        [TestCase("Baldur's Gate: Enhanced Edition (v2.6.6.0-p) [MACOS MULTI][GOG]", "Baldur's Gate: Enhanced Edition")]
        [TestCase("9 Kings v1.0-mac-rc14 [macOS Multi] [GOG]", "9 Kings")]
        [TestCase("Necesse v1.4.0 [macOS Intel Multi] [Preactivated]", "Necesse")]
        [TestCase("Machine Mind v1.1.7 [macOS Multi] [DRM Free]", "Machine Mind")]
        [TestCase("Microsoft.Office.2021.LTSC.v16.70[MACOSx64 MULTI CRACK]", "Microsoft Office 2021 LTSC")]
        [TestCase("LooPlayer.v0.9.4-NoTag [MACOSarm64 Multi Preactivated]", "LooPlayer")]
        [TestCase("IDA.Pro.V9.2.2025-NekjR [MacOS.ARM64.EN.Crack]", "IDA Pro")]
        [TestCase("First.Game.MacOS-GROUP", "First Game", Description = "Not measured")]
        [TestCase("First.Game.MacOSX-GROUP", "First Game", Description = "Not measured")]
        [TestCase("First.Game.v1.2.OSX-GROUP", "First Game", Description = "Not measured")]
        [TestCase("[MAC] First Game", "First Game", Description = "Not measured")]
        public void should_read_a_mac_version(string releaseTitle, string gameTitle)
        {
            VerifyPlatformOfTheName(releaseTitle, gameTitle, "mac");
        }

        [TestCase("Final Fantasy VII Remake Intergrade (v.1.005) [LinuxRuleZ] [Linux MULTI PORTABLE] [PREACTIVATED]", "Final Fantasy VII Remake Intergrade")]
        [TestCase("FINAL.FANTASY.VII.REBIRTH (v1.004).11.DLC [LinuxRuleZ] (Linux Multi Précracké)", "FINAL FANTASY VII REBIRTH")]
        [TestCase("Age.Of.Empires.II.Definitive.Edition-[LinuxRuleZ] [Linux MULTI PORTABLE] [PREACTIVATED]", "Age Of Empires II Definitive Edition")]
        [TestCase("Hex Of Steel (v.8.4.5 Patch 1) [LinuxRuleZ!] [Linux MULTI PORTABLE] [PREACTIVATED]", "Hex Of Steel")]
        [TestCase("Darkest Dungeon (v26186c) [LINUX MULTI][GOG]", "Darkest Dungeon")]
        [TestCase("Dwarf Fortress - v53.11 [Linux - EN - PORTABLE]", "Dwarf Fortress")]
        [TestCase("Inscryption v1.10 (Linux Multi DRM Free) -$t3rling", "Inscryption")]
        [TestCase("Alien.Isolation.Linux-v1.0.8-ACTiVATED", "Alien Isolation")]
        [TestCase("Sid.Meiers.Civilization.VII.Linux-Razor1911", "Sid Meiers Civilization VII")]
        [TestCase("Roon.V2.70.1671 [LINUXx64 MULTI PATCH]", "Roon")]
        [TestCase("[LINUX] Second Game", "Second Game", Description = "Not measured")]
        public void should_read_a_linux_version(string releaseTitle, string gameTitle)
        {
            VerifyPlatformOfTheName(releaseTitle, gameTitle, "linux");
        }

        private static void VerifyPlatformOfTheName(string releaseTitle, string gameTitle, string platformKey)
        {
            foreach (var categories in new int[][] { null, [Pc], [Mac], [PcGames], [Pc, Mac] })
            {
                var result = GameReleaseParser.Parse(releaseTitle, categories);

                result.GameTitle.Should().Be(gameTitle);
                result.PlatformKey.Should().Be(platformKey);
            }
        }

        // No item of the sample has this category. An indexer may give it with its parent.
        [TestCase(Mac)]
        [TestCase(Pc, Mac)]
        [TestCase(Mac, PcGames)]
        public void should_parse_mac_from_its_category(params int[] categories)
        {
            GameReleaseParser.Parse("Duckload-TENOKE", categories).PlatformKey.Should().Be("mac");
        }

        [TestCase("RoadOut (v1.2.15.0) [WIN X64 MULTI] [GOG]")]
        [TestCase("Machinarium Collectors Edition v5835-a [WIN MULTI] [GOG]")]
        [TestCase("Orange.Tree.Samples.Flute.Flight.V1.0.0.(KONTAKT)-Ohsie [[WINx64][MACx64] EN UNLOCKED]")]
        [TestCase("Ultimate.Bundle.Blender.v25.12.2026.(Blender)-NOTAG [[WIN][MACOS][LINUX] EN PREACTIVATED]")]
        [TestCase("Sonuscore.Dark.Machina.And.Motion.Textures.Expansion.The.Pulse.v1.1.0.KONTAKT[Win-Mac X64 ENG Unlocked]")]
        [TestCase("Figaro.v1.4.2.Win.And.MacOSX.And.Linux-superhivemarket")]
        public void should_read_a_version_that_names_windows_as_pc(string releaseTitle)
        {
            GameReleaseParser.Parse(releaseTitle).PlatformKey.Should().Be("pc");
            GameReleaseParser.Parse(releaseTitle, [Pc]).PlatformKey.Should().Be("pc");
            GameReleaseParser.Parse(releaseTitle, [Mac]).PlatformKey.Should().Be("pc");
        }

        // Not measured
        [Test]
        public void should_not_choose_between_mac_and_linux()
        {
            GameReleaseParser.Parse("Third Game v1.0 [macOS][Linux]").PlatformKey.Should().BeNull();
            GameReleaseParser.Parse("Third Game v1.0 [macOS][Linux]", [Pc]).PlatformKey.Should().BeNull();
        }

        [TestCase("Machick.2.v1.1.8-TENOKE", "Machick 2")]
        [TestCase("Divi.Machine.6.5.4-NOTAG", "Divi Machine 6.5.4")]
        [TestCase("Mac And Linux v1.0-GROUP", "Mac And Linux", Description = "Not measured")]
        public void should_not_take_the_title_of_a_game_for_its_system(string releaseTitle, string gameTitle)
        {
            var result = GameReleaseParser.Parse(releaseTitle, [Pc]);

            result.GameTitle.Should().Be(gameTitle);
            result.PlatformKey.Should().Be("pc");
        }

        [TestCase("The.Legend.Of.Zelda.Tears.Of.The.Kingdom-ElAmigos [RECOMPILED]")]
        [TestCase("The.Legend.of.Zelda.Links.Awakening.(v1.1.0.Port.v0.6.0)-ElAmigos.[RECOMPILED]")]
        [TestCase("Legend.of.Zelda.Ocarina.of.Time.v1.1.1.NSW2.for.PC-[FitGirl Repack]")]
        [TestCase("The.Legend.of.Zelda.Echoes.of.Wisdom.v1.0.1.NSW.for.PC.REPACK-KaOs")]
        public void should_flag_a_recomp(string releaseTitle)
        {
            GameReleaseParser.Parse(releaseTitle, [Pc]).IsRecomp.Should().BeTrue();
        }

        [TestCase("[SWITCH] The.Legend.of.Zelda.Echoes.of Wisdom [EUR - MULTi] XCI -MBC")]
        [TestCase("Supraland-PLAZA")]
        public void should_not_flag_an_original_release_as_a_recomp(string releaseTitle)
        {
            GameReleaseParser.Parse(releaseTitle).IsRecomp.Should().BeFalse();
        }

        // The category holds more than games. The name is read as is: no Game has such a title.
        [Test]
        public void should_read_a_title_that_is_not_a_game()
        {
            var result = GameReleaseParser.Parse("Esprit.Dog.Chiot.Formation.Complete.2023.VFF.720p.WEB.AAC.2.0.x264-NOTAG", [Pc]);

            result.GameTitle.Should().Be("Esprit Dog Chiot Formation Complete 2023 VFF 720p WEB AAC 2.0 x264");
            result.Version.Should().BeNull();
            result.Criteria.Formats.Should().BeEmpty();
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("[SWITCH]")]
        [TestCase("[SWITCH] v1.0 [EU - MULTI] NSP")]
        public void should_return_null_without_a_game_title(string releaseTitle)
        {
            GameReleaseParser.Parse(releaseTitle).Should().BeNull();
        }
    }
}
