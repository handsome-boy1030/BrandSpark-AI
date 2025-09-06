using Microsoft.EntityFrameworkCore;
using MyAiChatApp.Common.Entities;
using MyAiChatApp.Common.Exceptions;

namespace MyAiChatApp.Core.config
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        // DbSet<T> 属性代表数据库中的一张表
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<UserSettings> UserSettings { get; set; }
        public DbSet<ChatSession> ChatSessions { get; set; }
        public DbSet<Document> Documents { get; set; } = null!;
        public DbSet<DocumentChunk> DocumentChunks { get; set; } = null!;
        public DbSet<Image> Images { get; set; } = null!;
        public DbSet<MindMapSession> MindMapSessions { get; set; }
        public DbSet<Tag> Tags { get; set; } = null!;
        public DbSet<DocumentTag> DocumentTags { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // --- 用户与角色的多对多关系 ---
            modelBuilder.Entity<UserRole>()
                .HasKey(ur => new { ur.UserId, ur.RoleId }); // 设置复合主键

            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(ur => ur.UserId);

            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId);

            // --- 用户与用户设置的一对一关系 (共享主键) ---
            // UserSettings 的 UserId 既是主键，又是指向 User 的外键
            modelBuilder.Entity<UserSettings>(entity =>
            {
                // 定义 UserSettings 有一个 User，User 也有一个 UserSettings
                // HasForeignKey<UserSettings>(us => us.UserId) 明确 UserId 是外键
                // 同时 UserId 也是 UserSettings 的主键，EF Core 会识别为共享主键的 1-to-1 关系
                entity.HasOne(us => us.User) // UserSettings 有一个 User
                    .WithOne() // User 也有一个 UserSettings (这里假设 User 实体没有 UserSettings 导航属性)
                    // .WithOne(u => u.UserSettings) // 如果 User 实体中有 public UserSettings UserSettings { get; set; }，则使用这个
                    .HasForeignKey<UserSettings>(us => us.UserId) // UserSettings 的 UserId 是外键
                    .OnDelete(DeleteBehavior.Cascade); // 当用户被删除时，其设置也级联删除 (通常是合理的)

                // 配置所有属性的默认值和列类型 (与实体中定义的默认值保持一致，并确保数据库层面正确)
                entity.Property(e => e.Theme)
                    .HasDefaultValue("light")
                    .IsRequired(); // 再次强调是必填的

                // AiPersona 字段是可空的 string?，不需要设置 HasDefaultValue 或 IsRequired()

                entity.Property(e => e.Language)
                    .HasDefaultValue("zh-CN")
                    .IsRequired(); // 再次强调是必填的

                entity.Property(e => e.Temperature)
                    .HasDefaultValue(0.7m)
                    .HasColumnType("decimal(3,2)"); // 明确数据库列类型和精度

                entity.Property(e => e.TopP)
                    .HasDefaultValue(0.9m)
                    .HasColumnType("decimal(3,2)"); // 明确数据库列类型和精度

                entity.Property(e => e.AiModelName)
                    .HasDefaultValue("deepseek-chat")
                    .HasMaxLength(100) // 确保最大长度也在这里配置
                    .IsRequired(); // 再次强调是必填的
            });


            // --- ChatSession 和 ChatMessage 的一对多关系 ---
            modelBuilder.Entity<ChatSession>(session =>
            {
                session.HasMany(s => s.Messages)
                    .WithOne()
                    .HasForeignKey(m => m.ChatSessionId)
                    .HasPrincipalKey(s => s.Id);

                session.HasOne(s => s.User)
                    .WithMany()
                    .HasForeignKey(s => s.UserId);
            });

            // --- ChatMessage 与 User 的关系 ---
            modelBuilder.Entity<ChatMessage>(message =>
            {
                message.HasOne(m => m.User)
                    .WithMany(u => u.ChatMessages)
                    .HasForeignKey(m => m.UserId)
                    .OnDelete(DeleteBehavior.Restrict); // 防止删除用户时级联删除聊天记录
            });
            // 添加唯一索引防止重复上传 
            modelBuilder.Entity<Document>()
                .HasIndex(d => new { d.UserId, d.FileName, d.FileSize });

            // 配置 DocumentChunk 和 Document 之间的一对多关系
            modelBuilder.Entity<DocumentChunk>()
                .HasOne(dc => dc.Document)
                .WithMany(d => d.Chunks)
                .HasForeignKey(dc => dc.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);

            // 配置 Document 与 ChatSession 的关系为可选（一-对-多，但“一”是可选的）
            modelBuilder.Entity<Document>()
                .HasOne(d => d.ChatSession)
                .WithMany(s => s.Documents) // 假设 ChatSession 中有 public ICollection<Document> Documents { get; set; }
                .HasForeignKey(d => d.ChatSessionId)
                .IsRequired(false); // 设置为 false 表示外键可为空

            // 配置 Document 和 Tag 的多对多关系 ---
            modelBuilder.Entity<DocumentTag>()
                .HasKey(dt => new { dt.DocumentId, dt.TagId }); // 设置复合主键

            modelBuilder.Entity<DocumentTag>()
                .HasOne(dt => dt.Document)
                .WithMany(d => d.DocumentTags)
                .HasForeignKey(dt => dt.DocumentId);

            modelBuilder.Entity<DocumentTag>()
                .HasOne(dt => dt.Tag)
                .WithMany(t => t.DocumentTags)
                .HasForeignKey(dt => dt.TagId);

            // 配置 ChatMessage 与 Image 之间的一对多关系
            modelBuilder.Entity<ChatMessage>()
                .HasMany(cm => cm.Images) // 一个 ChatMessage 有多个 Image
                .WithOne(i => i.ChatMessage) // 一个 Image 只有一个 ChatMessage
                .HasForeignKey(i => i.ChatMessageId) // 在 Image 表中，外键是 ChatMessageId
                .OnDelete(DeleteBehavior.Cascade); // 当删除 ChatMessage 时，自动删除关联的 Image
        }
    }
}