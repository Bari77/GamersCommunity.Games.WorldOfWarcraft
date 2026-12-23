using GamersCommunity.Core.Outbox;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Database.Context;

public partial class WorldOfWarcraftDbContext : DbContext
{
    public WorldOfWarcraftDbContext(DbContextOptions<WorldOfWarcraftDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Alignment> Alignments { get; set; } = null!;

    public virtual DbSet<Character> Characters { get; set; } = null!;

    public virtual DbSet<CharacterJob> CharacterJobs { get; set; } = null!;

    public virtual DbSet<Class> Classes { get; set; } = null!;

    public virtual DbSet<Direction> Directions { get; set; } = null!;

    public virtual DbSet<Event> Events { get; set; } = null!;

    public virtual DbSet<EventParticipant> EventParticipants { get; set; } = null!;

    public virtual DbSet<EventParticipantStatus> EventParticipantStatuses { get; set; } = null!;

    public virtual DbSet<GamePost> GamePosts { get; set; } = null!;

    public virtual DbSet<GamePostStatus> GamePostStatuses { get; set; } = null!;

    public virtual DbSet<Guild> Guilds { get; set; } = null!;

    public virtual DbSet<GuildLink> GuildLinks { get; set; } = null!;

    public virtual DbSet<GuildMember> GuildMembers { get; set; } = null!;

    public virtual DbSet<GuildOrientation> GuildOrientations { get; set; } = null!;

    public virtual DbSet<GuildRank> GuildRanks { get; set; } = null!;

    public virtual DbSet<GuildApplication> GuildApplications { get; set; } = null!;

    public virtual DbSet<GuildApplicationStatus> GuildApplicationStatuses { get; set; } = null!;

    public virtual DbSet<GuildVip> GuildVips { get; set; } = null!;

    public virtual DbSet<Job> Jobs { get; set; } = null!;

    public virtual DbSet<LfgAd> LfgAds { get; set; } = null!;

    public virtual DbSet<PlatformUserSnapshot> PlatformUserSnapshots { get; set; } = null!;

    public virtual DbSet<Player> Players { get; set; } = null!;

    public virtual DbSet<PlayerLink> PlayerLinks { get; set; } = null!;

    public virtual DbSet<PlayerPicture> PlayerPictures { get; set; } = null!;

    public virtual DbSet<PlayerRank> PlayerRanks { get; set; } = null!;

    public virtual DbSet<PlayerStream> PlayerStreams { get; set; } = null!;

    public virtual DbSet<PlayerVideo> PlayerVideos { get; set; } = null!;

    public virtual DbSet<PlayerVip> PlayerVips { get; set; } = null!;

    public virtual DbSet<Race> Races { get; set; } = null!;

    public virtual DbSet<RaceClass> RaceClasses { get; set; } = null!;

    public virtual DbSet<Roster> Rosters { get; set; } = null!;

    public virtual DbSet<RosterMember> RosterMembers { get; set; } = null!;

    public virtual DbSet<Server> Servers { get; set; } = null!;

    public virtual DbSet<Specialization> Specializations { get; set; } = null!;

    public virtual DbSet<SpecializationClass> SpecializationClasses { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AddOutbox();

        modelBuilder.Entity<Alignment>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Alignement");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(50);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<Character>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Character");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.IdPlayer).HasDefaultValue(1);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Pseudo).HasMaxLength(50);
            entity.Property(e => e.Sentence).HasColumnType("text");

            entity.HasOne(d => d.IdAlignmentNavigation).WithMany(p => p.Characters)
                .HasForeignKey(d => d.IdAlignment)
                .HasConstraintName("FK_Character_Alignment");

            entity.HasOne(d => d.IdDirectionNavigation).WithMany(p => p.Characters)
                .HasForeignKey(d => d.IdDirection)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Character_Direction");

            entity.HasOne(d => d.IdMainSpecializationClassNavigation).WithMany(p => p.CharacterIdMainSpecializationClassNavigations)
                .HasForeignKey(d => d.IdMainSpecializationClass)
                .HasConstraintName("FK_Character_SpecializationClass1");

            entity.HasOne(d => d.IdPlayerNavigation).WithMany(p => p.Characters)
                .HasForeignKey(d => d.IdPlayer)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Character_Player");

            entity.HasOne(d => d.IdRaceNavigation).WithMany(p => p.Characters)
                .HasForeignKey(d => d.IdRace)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Character_Race");

            entity.HasOne(d => d.IdSecondarySpecializationClassNavigation).WithMany(p => p.CharacterIdSecondarySpecializationClassNavigations)
                .HasForeignKey(d => d.IdSecondarySpecializationClass)
                .HasConstraintName("FK_Character_SpecializationClass2");

            entity.HasOne(d => d.IdServerNavigation).WithMany(p => p.Characters)
                .HasForeignKey(d => d.IdServer)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Character_Server");
        });

        modelBuilder.Entity<CharacterJob>(entity =>
        {
            entity.ToTable("CharacterJob");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdCharacterNavigation).WithMany(p => p.CharacterJobs)
                .HasForeignKey(d => d.IdCharacter)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CharacterJob_Character");

            entity.HasOne(d => d.IdJobNavigation).WithMany(p => p.CharacterJobs)
                .HasForeignKey(d => d.IdJob)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CharacterJob_Job");
        });

        modelBuilder.Entity<Class>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Class");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(50);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<Direction>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Direction");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(50);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Event");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.DateHourBegin).HasColumnType("datetime");
            entity.Property(e => e.DateHourEnd).HasColumnType("datetime");
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.Entitled).HasMaxLength(50);
            entity.Property(e => e.Location).HasMaxLength(50);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Picture)
                .HasDefaultValue("http://icon-icons.com/icons2/632/PNG/512/event-planner_icon-icons.com_58034.png")
                .HasColumnType("text");

            entity.HasOne(d => d.IdAlignmentsNavigation).WithMany(p => p.Events)
                .HasForeignKey(d => d.IdAlignments)
                .HasConstraintName("FK_Event_Alignment");

            entity.HasOne(d => d.IdOrganizerNavigation).WithMany(p => p.Events)
                .HasForeignKey(d => d.IdOrganizer)
                .HasConstraintName("FK_Event_Character");
        });

        modelBuilder.Entity<EventParticipant>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_tb_wow_ge_event_participant");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdCharactersNavigation).WithMany(p => p.EventParticipants)
                .HasForeignKey(d => d.IdCharacters)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_tb_wow_ge_event_participant_tb_wow_ge_personnage");

            entity.HasOne(d => d.IdEventNavigation).WithMany(p => p.EventParticipants)
                .HasForeignKey(d => d.IdEvent)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_tb_wow_ge_event_participant_tb_wow_ge_event");

            entity.HasOne(d => d.IdStatusNavigation).WithMany(p => p.EventParticipants)
                .HasForeignKey(d => d.IdStatus)
                .HasConstraintName("FK_EventParticipant_Status");
        });

        modelBuilder.Entity<EventParticipantStatus>(entity =>
        {
            entity.ToTable("EventParticipantStatus");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(150);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<GamePost>(entity =>
        {
            entity.ToTable("GamePost");

            entity.Property(e => e.Body).HasMaxLength(4000);
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.MediaKind).HasMaxLength(32);
            entity.Property(e => e.MediaUrl).HasMaxLength(500);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModeratedAt).HasColumnType("datetime");
            entity.Property(e => e.ModerationReason).HasMaxLength(500);

            // Drives both the guild wall (approved, newest first) and the officer moderation queue.
            entity.HasIndex(e => new { e.IdGuild, e.IdStatus, e.CreationDate }, "IX_GamePost_GuildWall");

            entity.HasOne(d => d.IdPlayerNavigation).WithMany(p => p.GamePosts)
                .HasForeignKey(d => d.IdPlayer)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GamePost_Player");

            entity.HasOne(d => d.IdGuildNavigation).WithMany(p => p.GamePosts)
                .HasForeignKey(d => d.IdGuild)
                .HasConstraintName("FK_GamePost_Guild");

            entity.HasOne(d => d.IdModeratorNavigation).WithMany()
                .HasForeignKey(d => d.IdModerator)
                .HasConstraintName("FK_GamePost_Moderator");

            entity.HasOne(d => d.IdStatusNavigation).WithMany(p => p.GamePosts)
                .HasForeignKey(d => d.IdStatus)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GamePost_Status");

            entity.HasOne(d => d.IdMinimumRankNavigation).WithMany()
                .HasForeignKey(d => d.IdMinimumRank)
                .HasConstraintName("FK_GamePost_MinimumRank");
        });

        modelBuilder.Entity<GamePostStatus>(entity =>
        {
            entity.ToTable("GamePostStatus");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(150);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<LfgAd>(entity =>
        {
            entity.ToTable("LfgAd");

            entity.Property(e => e.Body).HasMaxLength(2000);
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ExpiresAt).HasColumnType("datetime");
            entity.Property(e => e.Kind).HasMaxLength(32);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Title).HasMaxLength(255);

            entity.HasOne(d => d.IdPlayerNavigation).WithMany(p => p.LfgAds)
                .HasForeignKey(d => d.IdPlayer)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LfgAd_Player");

            entity.HasOne(d => d.IdGuildNavigation).WithMany(p => p.LfgAds)
                .HasForeignKey(d => d.IdGuild)
                .HasConstraintName("FK_LfgAd_Guild");

            entity.HasOne(d => d.IdServerNavigation).WithMany()
                .HasForeignKey(d => d.IdServer)
                .HasConstraintName("FK_LfgAd_Server");

            entity.HasOne(d => d.IdDirectionNavigation).WithMany()
                .HasForeignKey(d => d.IdDirection)
                .HasConstraintName("FK_LfgAd_Direction");
        });

        modelBuilder.Entity<Guild>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(50);
            entity.Property(e => e.Discriminator).HasMaxLength(4);
            entity.HasIndex(e => new { e.Entitled, e.Discriminator }, "UQ_Guild_Handle").IsUnique();
            entity.Property(e => e.LayoutJson).HasColumnType("nvarchar(max)");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Sentence).HasColumnType("text");

            // Every guild wears a crest, so the parts default to a neutral tabard instead of
            // being nullable.
            entity.Property(e => e.CrestEmblem).HasDefaultValue(GuildCrestDefaults.Emblem);
            entity.Property(e => e.CrestBorder).HasDefaultValue(GuildCrestDefaults.Border);
            entity.Property(e => e.CrestEmblemColor).HasMaxLength(7).HasDefaultValue(GuildCrestDefaults.EmblemColor);
            entity.Property(e => e.CrestBorderColor).HasMaxLength(7).HasDefaultValue(GuildCrestDefaults.BorderColor);
            entity.Property(e => e.CrestBackgroundColor).HasMaxLength(7).HasDefaultValue(GuildCrestDefaults.BackgroundColor);

            entity.HasOne(d => d.IdLeaderNavigation).WithMany(p => p.Guilds)
                .HasForeignKey(d => d.IdLeader)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Guilds_Characters");

            entity.HasOne(d => d.IdOrientationNavigation).WithMany(p => p.Guilds)
                .HasForeignKey(d => d.IdOrientation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Guilds_GuildOrientations");

            entity.HasOne(d => d.IdServerNavigation).WithMany(p => p.Guilds)
                .HasForeignKey(d => d.IdServer)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Guilds_Servers");
        });

        modelBuilder.Entity<GuildOrientation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_GuildOrientation");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(50);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<GuildRank>(entity =>
        {
            entity.ToTable("GuildRank");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(150);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<GuildMember>(entity =>
        {
            entity.ToTable("GuildMember");

            entity.HasKey(e => e.Id).HasName("PK_GuildMember");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            // A character belongs to one guild at most.
            entity.HasIndex(e => e.IdCharacter, "UQ_GuildMember_Character").IsUnique();

            entity.HasOne(d => d.IdGuildNavigation).WithMany(p => p.GuildMembers)
                .HasForeignKey(d => d.IdGuild)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GuildMember_Guild");

            entity.HasOne(d => d.IdCharacterNavigation).WithMany(p => p.GuildMembers)
                .HasForeignKey(d => d.IdCharacter)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GuildMember_Character");

            entity.HasOne(d => d.IdGuildRankNavigation).WithMany(p => p.GuildMembers)
                .HasForeignKey(d => d.IdGuildRank)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GuildMember_GuildRank");
        });

        modelBuilder.Entity<GuildLink>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Icon).HasMaxLength(30);
            entity.Property(e => e.Url).HasColumnType("text");
            entity.Property(e => e.Label).HasMaxLength(50).HasDefaultValue("");
            entity.Property(e => e.Position).HasDefaultValue(0);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdGuildNavigation).WithMany(p => p.GuildLinks)
                .HasForeignKey(d => d.IdGuild)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GuildLinks_Guild");
        });

        modelBuilder.Entity<GuildApplication>(entity =>
        {
            entity.ToTable("GuildApplication");

            entity.HasKey(e => e.Id).HasName("PK_GuildApplication");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Message).HasMaxLength(1000);
            entity.Property(e => e.ReviewedAt).HasColumnType("datetime");

            // Officer review queue, and the "already applied?" lookup on a guild sheet.
            entity.HasIndex(e => new { e.IdGuild, e.IdStatus }, "IX_GuildApplication_Review");
            entity.HasIndex(e => new { e.IdCharacter, e.IdStatus }, "IX_GuildApplication_Candidate");

            entity.HasOne(d => d.IdGuildNavigation).WithMany(p => p.GuildApplications)
                .HasForeignKey(d => d.IdGuild)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GuildApplication_Guild");

            entity.HasOne(d => d.IdCharacterNavigation).WithMany(p => p.GuildApplications)
                .HasForeignKey(d => d.IdCharacter)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GuildApplication_Character");

            entity.HasOne(d => d.IdReviewerNavigation).WithMany()
                .HasForeignKey(d => d.IdReviewer)
                .HasConstraintName("FK_GuildApplication_Reviewer");

            entity.HasOne(d => d.IdStatusNavigation).WithMany(p => p.GuildApplications)
                .HasForeignKey(d => d.IdStatus)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GuildApplication_Status");
        });

        modelBuilder.Entity<GuildApplicationStatus>(entity =>
        {
            entity.ToTable("GuildApplicationStatus");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(150);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<GuildVip>(entity =>
        {
            entity.ToTable("GuildVip");

            entity.Property(e => e.BeginDate).HasColumnType("datetime");
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.Messages).HasColumnType("text");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdGuildNavigation).WithMany(p => p.GuildVips)
                .HasForeignKey(d => d.IdGuild)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GuildVip_Guilds");
        });

        modelBuilder.Entity<Job>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(50);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<PlatformUserSnapshot>(entity =>
        {
            entity.ToTable("PlatformUserSnapshot");

            entity.HasKey(e => e.PlatformUserPublicId);

            entity.Property(e => e.PlatformUserPublicId).ValueGeneratedNever();
            entity.Property(e => e.Nickname).HasMaxLength(50);
            entity.Property(e => e.Discriminator).HasMaxLength(8);
            entity.Property(e => e.AvatarUrl).HasMaxLength(512);
            entity.Property(e => e.UpdatedAt).HasColumnType("datetime");
        });

        modelBuilder.Entity<Player>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.IdUser).HasDefaultValue(1);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.PresentationIg).HasColumnType("text");
            entity.Property(e => e.PresentationIrl).HasColumnType("text");
            entity.Property(e => e.LayoutJson).HasColumnType("nvarchar(max)");
            entity.Property(e => e.SuccessPoints).HasDefaultValue(0);

            entity.HasIndex(e => e.IdKeycloak)
                .IsUnique()
                .HasFilter("[IdKeycloak] IS NOT NULL");
            entity.HasIndex(e => e.PlatformUserPublicId)
                .IsUnique()
                .HasFilter("[PlatformUserPublicId] IS NOT NULL");
        });

        modelBuilder.Entity<PlayerLink>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Url).HasColumnType("text");
            entity.Property(e => e.Label).HasMaxLength(50).HasDefaultValue("");
            entity.Property(e => e.Icon).HasMaxLength(30);
            entity.Property(e => e.Position).HasDefaultValue(0);

            entity.HasOne(d => d.IdPlayerNavigation).WithMany(p => p.PlayerLinks)
                .HasForeignKey(d => d.IdPlayer)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayerLinks_Player");
        });

        modelBuilder.Entity<PlayerPicture>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Title).HasMaxLength(50);
            entity.Property(e => e.Url).HasColumnType("text");

            entity.HasOne(d => d.IdPlayerNavigation).WithMany(p => p.PlayerPictures)
                .HasForeignKey(d => d.IdPlayer)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayerPictures_Player");
        });

        modelBuilder.Entity<PlayerRank>(entity =>
        {
            entity.ToTable("PlayerRank");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdPlayerNavigation).WithMany(p => p.PlayerRanks)
                .HasForeignKey(d => d.IdPlayer)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayerRank_Player");
        });

        modelBuilder.Entity<PlayerStream>(entity =>
        {
            entity.ToTable("PlayerStream");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Url).HasColumnType("text");

            entity.HasOne(d => d.IdPlayerNavigation).WithMany(p => p.PlayerStreams)
                .HasForeignKey(d => d.IdPlayer)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayerStream_Player");
        });

        modelBuilder.Entity<PlayerVideo>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Title).HasMaxLength(50);
            entity.Property(e => e.Url).HasColumnType("text");

            entity.HasOne(d => d.IdPlayerNavigation).WithMany(p => p.PlayerVideos)
                .HasForeignKey(d => d.IdPlayer)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayerVideos_Player");
        });

        modelBuilder.Entity<PlayerVip>(entity =>
        {
            entity.ToTable("PlayerVip");

            entity.Property(e => e.BeginDate).HasColumnType("datetime");
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.Messages).HasColumnType("text");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdPlayerNavigation).WithMany(p => p.PlayerVips)
                .HasForeignKey(d => d.IdPlayer)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayerVip_Player");
        });

        modelBuilder.Entity<Race>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(50);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<RaceClass>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdClassNavigation).WithMany(p => p.RaceClasses)
                .HasForeignKey(d => d.IdClass)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RaceClasses_Class");

            entity.HasOne(d => d.IdRaceNavigation).WithMany(p => p.RaceClasses)
                .HasForeignKey(d => d.IdRace)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RaceClasses_Race");
        });

        modelBuilder.Entity<Roster>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdDirectionNavigation).WithMany(p => p.Rosters)
                .HasForeignKey(d => d.IdDirection)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Rosters_Direction");

            entity.HasOne(d => d.IdGuildNavigation).WithMany(p => p.Rosters)
                .HasForeignKey(d => d.IdGuild)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Rosters_Guild");
        });

        modelBuilder.Entity<RosterMember>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdCharacterNavigation).WithMany(p => p.RosterMembers)
                .HasForeignKey(d => d.IdCharacter)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RosterMembers_Character");

            entity.HasOne(d => d.IdRosterNavigation).WithMany(p => p.RosterMembers)
                .HasForeignKey(d => d.IdRoster)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RosterMembers_Roster");

            entity.HasOne(d => d.IdSpecializationNavigation).WithMany(p => p.RosterMembers)
                .HasForeignKey(d => d.IdSpecialization)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RosterMembers_Specialization");
        });

        modelBuilder.Entity<Server>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(50);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<Specialization>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(50);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<SpecializationClass>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(50);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdClassNavigation).WithMany(p => p.SpecializationClasses)
                .HasForeignKey(d => d.IdClass)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SpecializationClasses_Class");

            entity.HasOne(d => d.IdSpecializationNavigation).WithMany(p => p.SpecializationClasses)
                .HasForeignKey(d => d.IdSpecialization)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SpecializationClasses_Specialization");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
