using System;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

sealed class LanguageSpec {
    internal string Name, FontName, Guide, Beginner;
    internal string[] Words;
    internal bool Rtl, Latin;
    internal LanguageSpec(string name,string font,string words,string beginner,bool rtl,bool latin,string guide) {
        Name=name; FontName=font; Words=words.Normalize(NormalizationForm.FormC).Split(' '); Beginner=beginner.Normalize(NormalizationForm.FormC); Rtl=rtl; Latin=latin; Guide=guide;
        if(!LanguageData.IsLetterPractice(Beginner))throw new ArgumentException("Beginner content must contain letters, combining marks and spaces only: "+name);
    }
    public override string ToString() { return Name; }
}
static class LanguageData {
    // Small, hand-selected practice vocabularies, not translated UI or a downloaded corpus.
    // Punjabi uses Gurmukhi. Sindhi uses the Perso-Arabic script; see LANGUAGE-NOTES.txt.
    internal static LanguageSpec[] Create(string english,string turkish) {
        return new[] {
            new LanguageSpec("English","Consolas",english,"f j ff jj fj jf fff jjj fjfj jfjf",false,true,"US tuş rehberi"),
            new LanguageSpec("Chinese (Simplified)","Microsoft YaHei UI","水 家 书 天 夜 花 太阳 月亮 朋友 天空 孩子 风","人 口 日 月 水 木 山 火",false,false,"Çince IME / sistem klavyesi"),
            new LanguageSpec("Hindi","Nirmala UI","पानी घर किताब दिन रात फूल सूरज चाँद दोस्त हवा खाना बच्चा","अ आ इ ई उ ऊ क म",false,false,"Devanagari sistem klavyesi"),
            new LanguageSpec("Spanish","Consolas","agua casa libro día noche flor sol luna amigo cielo niño viento","f j ff jj fj jf",false,true,"Sistem klavyesi · İspanyolca aksanlar"),
            new LanguageSpec("French","Consolas","eau maison livre jour nuit fleur soleil lune ami ciel enfant vent","f j ff jj fj jf",false,true,"Sistem klavyesi · Fransızca aksanlar"),
            new LanguageSpec("Arabic","Segoe UI","ماء بيت كتاب يوم ليل زهرة شمس قمر صديق سماء طفل هواء","ا ب ت م ن س",true,false,"Arapça sistem klavyesi · sağdan sola"),
            new LanguageSpec("Bengali","Nirmala UI","জল বাড়ি বই দিন রাত ফুল সূর্য চাঁদ বন্ধু আকাশ শিশু খাবার","অ আ ই উ ক ম",false,false,"Bengalce sistem klavyesi"),
            new LanguageSpec("Portuguese","Consolas","água casa livro dia noite flor sol lua amigo céu criança vento","f j ff jj fj jf",false,true,"Sistem klavyesi · Portekizce aksanlar"),
            new LanguageSpec("Russian","Segoe UI","вода дом книга день ночь цветок солнце луна друг небо ребёнок ветер","а о м т н к",false,false,"Kiril sistem klavyesi"),
            new LanguageSpec("Urdu","Segoe UI","پانی گھر کتاب دن رات پھول سورج چاند دوست آسمان بچہ ہوا","ا ب ت م ن س",true,false,"Urduca sistem klavyesi · sağdan sola"),
            new LanguageSpec("Indonesian","Consolas","air rumah buku hari malam bunga matahari bulan teman langit anak angin","f j ff jj fj jf",false,true,"Sistem klavyesi · Endonezce"),
            new LanguageSpec("German","Consolas","Wasser Haus Buch Tag Nacht Blume Sonne Mond Freund Himmel Kind Wind","f j ff jj fj jf",false,true,"Sistem klavyesi · Almanca harfler"),
            new LanguageSpec("Japanese","Yu Gothic UI","水 家 本 日 夜 花 太陽 月 友達 空 子供 風","あ い う え お か き く",false,false,"Japonca IME / sistem klavyesi"),
            new LanguageSpec("Punjabi","Nirmala UI","ਪਾਣੀ ਘਰ ਕਿਤਾਬ ਦਿਨ ਰਾਤ ਫੁੱਲ ਸੂਰਜ ਚੰਦ ਦੋਸਤ ਅਸਮਾਨ ਬੱਚਾ ਹਵਾ","ਅ ਆ ਇ ਉ ਕ ਮ",false,false,"Gurmukhi sistem klavyesi"),
            new LanguageSpec("Sindhi","Segoe UI","پاڻي گهر ڪتاب سج چنڊ رات","ا ب ت م ن س",true,false,"Sindhi sistem klavyesi · sağdan sola"),
            new LanguageSpec("Türkçe","Consolas",turkish,"f j ff jj fj jf fff jjj fjfj jfjf",false,true,"Türkçe Q tuş rehberi")
        };
    }
    internal static string Normalize(string text) { return text.Normalize(NormalizationForm.FormC); }
    internal static int Units(string text) { return StringInfo.ParseCombiningCharacters(Normalize(text)).Length; }
    internal static bool IsLetterPractice(string text) {
        bool letter=false;
        for(int i=0;i<text.Length;i++) {
            if(text[i]==' ')continue;
            UnicodeCategory category=CharUnicodeInfo.GetUnicodeCategory(text,i);
            if(category==UnicodeCategory.UppercaseLetter || category==UnicodeCategory.LowercaseLetter || category==UnicodeCategory.TitlecaseLetter || category==UnicodeCategory.ModifierLetter || category==UnicodeCategory.OtherLetter)letter=true;
            else if(category!=UnicodeCategory.NonSpacingMark && category!=UnicodeCategory.SpacingCombiningMark && category!=UnicodeCategory.EnclosingMark)return false;
            if(char.IsHighSurrogate(text[i]))i++;
        }
        return letter;
    }
}

