using SQLite;

namespace ComponentVault.Core.Services.Storage;

/// <summary>
/// As mudanças nas tabelas, em ordem: o passo de número N leva o banco da versão N-1 à N. Um banco novo dá todos.
/// <para>
/// Depois de um Release, um passo não muda mais: quem já instalou não passa por ele de novo. Tabela ou coluna nova é
/// um passo novo no fim, em SQL escrito aqui, e não tirado das classes, que continuam mudando.
/// </para>
/// </summary>
internal static class DatabaseSteps
{
    public static IReadOnlyList<Action<SQLiteConnection>> All { get; } = [PreferencesAndShelf];

    // 1: as tabelas como nasceram. O "if not exists" é por quem usou o app antes de haver versão.
    private static void PreferencesAndShelf(SQLiteConnection db)
    {
        db.Execute("""create table if not exists "preferences" ("key" varchar primary key not null, "value" varchar)""");
        db.Execute("""create table if not exists "shelf" ("id" varchar primary key not null, "favorited_at" bigint, "seen_at" bigint, "variant" varchar)""");
    }
}
