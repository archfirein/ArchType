using System;using System.Linq;using System.Collections.Generic;
sealed class UiText {
 internal readonly int Language;
 readonly Dictionary<string,string> values=new Dictionary<string,string>();
 internal static readonly string[] Names={"English","简体中文","हिन्दी","Español","Français","العربية","বাংলা","Português","Русский","اردو","Bahasa Indonesia","Deutsch","日本語","ਪੰਜਾਬੀ","سنڌي","Türkçe"};
 internal static readonly Dictionary<int,UiText> All=new Dictionary<int,UiText>();
 internal string T(string key){string value;if(!values.TryGetValue(key,out value))throw new ArgumentException("Missing UI text: "+Language+" / "+key);return value;}
 internal System.Globalization.CultureInfo Culture {get{return System.Globalization.CultureInfo.GetCultureInfo(new[]{"en-US","zh-CN","hi-IN","es-ES","fr-FR","ar-SA","bn-IN","pt-PT","ru-RU","ur-PK","id-ID","de-DE","ja-JP","pa-IN","sd-Arab-PK","tr-TR"}[Language]);}}
 internal string F(string key,params object[] args){return string.Format(Culture,T(key),args);}
 internal IEnumerable<string> Keys {get{return values.Keys;}}
 UiText(int language){Language=language;}
 static void Add(int language,string core,string help,string themes,string levels,string fingers,string keycaps){var ui=new UiText(language);ui.Group("Practice|Time|Words|Beginner|Reset|Theme|Language|Target|Duration|Level|Numbers|Function|FunctionDesc|On|Off|Wpm|Accuracy|Elapsed|Remaining|Progress|Finished|TimeUp|Ready|Correct|Expected|Goal|Seconds|Minimize|Close",core);ui.Group("Hint|SettingsReset|Keyboard|Next|Finger|FixInput|ImeGuide|LayoutNotice|HomeHint|Unavailable|Open|Options|Select",help);ui.Group("Gray|Black|Blue|White|Yellow",themes);ui.Group("Level1|Level2|Level3|Level4|Level5|Level6|Level7",levels);ui.Group("LP|LR|LM|LI|RI|RM|RR|RP|Thumb",fingers);ui.Group("Space|Tab|Enter|Back|Caps|Shift|Ctrl|AltGr",keycaps);ui.values.Add("PhoneticGuide",language==1?"第1–6级请用英文模式练习定位键和拼音；第7级用拼音输入法确认汉字":language==12?"レベル1〜6は英数モードで位置とローマ字を練習。レベル7はIMEで日本語を確定":ui.T("ImeGuide"));ui.values.Add("Fullscreen",new[]{"Full screen","全屏","पूर्ण स्क्रीन","Pantalla completa","Plein écran","ملء الشاشة","পূর্ণ পর্দা","Ecrã inteiro","Полный экран","پوری سکرین","Layar penuh","Vollbild","全画面","ਪੂਰੀ ਸਕ੍ਰੀਨ","مڪمل اسڪرين","Tam ekran"}[language]);ui.values.Add("Restore",new[]{"Restore window","还原窗口","विंडो लौटाएँ","Restaurar ventana","Rétablir la fenêtre","استعادة النافذة","উইন্ডো ফেরান","Restaurar janela","Восстановить окно","ونڈو بحال کریں","Pulihkan jendela","Fenster wiederherstellen","ウィンドウに戻す","ਵਿੰਡੋ ਬਹਾਲ ਕਰੋ","ونڊو بحال ڪريو","Pencereye dön"}[language]);All.Add(language,ui);}
 void Group(string keys,string text){var k=keys.Split('|');var v=text.Split('|');if(k.Length!=v.Length)throw new Exception("UI row "+Language+" has "+v.Length+" values, expected "+k.Length+" / "+keys);for(int i=0;i<k.Length;i++)values.Add(k[i],v[i]);}
 static UiText(){
 Add(0,"Typing practice|Time|Words|Beginner|Restart|Theme|Language|Word target|Duration|Level|Numbers|Punctuation|Punctuation and special characters|On|Off|Net WPM|Accuracy|Elapsed|Remaining|Words|Complete|Time up|Start when ready|Correct|Expected: {0}|Target: {0}|s|Minimize|Close",
 "Start typing · Finish each word with Space|Changing test options starts a new test|Layout: {0}|Next: {0}|Finger: {0}|Backspace to the error; try the same key again|Confirm IME text, then press a separate Space|Use the shown Windows layout; no settings are changed|Index anchors: {0} / {1} · thumbs on Space|Compose this character with your layout / IME|Open list|Options|Select",
 "Gray|Black|Blue|White|Yellow","1 · Anchors|2 · Left home row|3 · Right home row|4 · Home row reach|5 · Upper row|6 · Lower row|7 · Mixed practice","Left little|Left ring|Left middle|Left index|Right index|Right middle|Right ring|Right little|Thumb","Space|Tab|Enter|Backspace|Caps|Shift|Ctrl|AltGr");
 Add(1,"打字练习|计时|字词|初学|重新开始|主题|语言|字词目标|时长|级别|数字|标点|标点和特殊符号|开|关|净 WPM|准确率|已用时间|剩余时间|字词|完成|时间到|准备好后开始输入|正确|应输入：{0}|目标：{0}|秒|最小化|关闭",
 "开始输入 · 用空格完成每个词|更改测试选项会开始新测试|键盘布局：{0}|下一键：{0}|手指：{0}|退格至错误处，再输入正确键|先确认输入法候选，再单独按空格|请使用所示 Windows 布局；本程序不更改设置|食指定位：{0} / {1} · 拇指按空格|请用布局或输入法组合此字符|打开列表|选项|选择",
 "灰色|黑色|蓝色|白色|黄色","1 · 定位键|2 · 拼音元音|3 · 基础声母|4 · 常用声母|5 · 上排与声母|6 · 组合声母|7 · 汉字词语","左小指|左无名指|左中指|左食指|右食指|右中指|右无名指|右小指|拇指","空格|Tab|回车|退格|大写|Shift|Ctrl|AltGr");
 Add(2,"टाइपिंग अभ्यास|समय|शब्द|शुरुआती|फिर शुरू करें|थीम|भाषा|शब्द लक्ष्य|अवधि|स्तर|संख्याएँ|विराम चिह्न|विराम चिह्न और विशेष वर्ण|चालू|बंद|शुद्ध WPM|शुद्धता|बीता समय|शेष समय|शब्द|पूरा हुआ|समय पूरा|तैयार होने पर लिखें|सही|अपेक्षित: {0}|लक्ष्य: {0}|सेकंड|छोटा करें|बंद करें",
 "लिखना शुरू करें · शब्द के बाद स्पेस दबाएँ|परीक्षा के विकल्प बदलने से नई परीक्षा शुरू होती है|कीबोर्ड: {0}|अगली कुंजी: {0}|उँगली: {0}|गलती तक बैकस्पेस करें; सही कुंजी फिर दबाएँ|IME का पाठ स्वीकार करें, फिर अलग स्पेस दबाएँ|दिखाया Windows लेआउट चुनें; सेटिंग नहीं बदलेगी|तर्जनी के आधार: {0} / {1} · स्पेस पर अँगूठे|यह वर्ण लेआउट या IME से बनाएँ|सूची खोलें|विकल्प|चुनें",
 "धूसर|काला|नीला|सफेद|पीला","1 · आधार कुंजियाँ|2 · बायाँ मध्य क्रम|3 · दायाँ मध्य क्रम|4 · मध्य क्रम विस्तार|5 · ऊपर का क्रम|6 · नीचे का क्रम|7 · मिश्रित अभ्यास","बाईं छोटी उँगली|बाईं अनामिका|बाईं मध्यमा|बाईं तर्जनी|दाईं तर्जनी|दाईं मध्यमा|दाईं अनामिका|दाईं छोटी उँगली|अँगूठा","स्पेस|टैब|एंटर|बैकस्पेस|कैप्स|Shift|Ctrl|AltGr");
 Add(3,"Práctica de escritura|Tiempo|Palabras|Inicial|Reiniciar|Tema|Idioma|Meta de palabras|Duración|Nivel|Números|Puntuación|Signos y caracteres especiales|Sí|No|PPM netas|Precisión|Transcurrido|Restante|Palabras|Completado|Tiempo agotado|Escribe cuando estés listo|Correcto|Se esperaba: {0}|Meta: {0}|s|Minimizar|Cerrar",
 "Empieza a escribir · Termina con Espacio|Los cambios en las opciones inician una prueba nueva|Teclado: {0}|Siguiente: {0}|Dedo: {0}|Borra hasta el error y pulsa la tecla correcta|Confirma el IME y pulsa otro Espacio|Usa esta distribución en Windows; no se cambia|Anclas de índices: {0} / {1} · pulgares en Espacio|Compón el carácter con tu teclado o IME|Abrir lista|Opciones|Elegir",
 "Gris|Negro|Azul|Blanco|Amarillo","1 · Anclas|2 · Fila base izquierda|3 · Fila base derecha|4 · Alcance central|5 · Fila superior|6 · Fila inferior|7 · Práctica mixta","Meñique izquierdo|Anular izquierdo|Medio izquierdo|Índice izquierdo|Índice derecho|Medio derecho|Anular derecho|Meñique derecho|Pulgar","Espacio|Tab|Intro|Retroceso|Bloq Mayús|Mayús|Ctrl|AltGr");
 Add(4,"Entraînement de frappe|Temps|Mots|Débutant|Recommencer|Thème|Langue|Objectif de mots|Durée|Niveau|Nombres|Ponctuation|Ponctuation et caractères spéciaux|Oui|Non|MPM net|Précision|Écoulé|Restant|Mots|Terminé|Temps écoulé|Commencez quand vous voulez|Correct|Attendu : {0}|Objectif : {0}|s|Réduire|Fermer",
 "Commencez à écrire · Espace termine le mot|Modifier les options du test lance un nouveau test|Clavier : {0}|Touche : {0}|Doigt : {0}|Effacez jusqu’à l’erreur puis réessayez|Validez l’IME puis appuyez sur un autre Espace|Utilisez ce clavier Windows ; aucun réglage modifié|Repères des index : {0} / {1} · pouces sur Espace|Composez ce caractère avec le clavier ou l’IME|Ouvrir|Options|Choisir",
 "Gris|Noir|Bleu|Blanc|Jaune","1 · Repères|2 · Repos gauche|3 · Repos droit|4 · Extension centrale|5 · Rangée haute|6 · Rangée basse|7 · Pratique mixte","Auriculaire gauche|Annulaire gauche|Majeur gauche|Index gauche|Index droit|Majeur droit|Annulaire droit|Auriculaire droit|Pouce","Espace|Tab|Entrée|Retour|Verr Maj|Maj|Ctrl|AltGr");
 Add(5,"تدريب الكتابة|الوقت|الكلمات|مبتدئ|إعادة البدء|السمة|اللغة|هدف الكلمات|المدة|المستوى|الأرقام|الترقيم|علامات الترقيم والرموز|تشغيل|إيقاف|السرعة الصافية|الدقة|المنقضي|المتبقي|الكلمات|اكتمل|انتهى الوقت|ابدأ عندما تكون مستعدًا|صحيح|المطلوب: {0}|الهدف: {0}|ث|تصغير|إغلاق",
 "ابدأ الكتابة · أنهِ كل كلمة بمسافة|يؤدي تغيير خيارات الاختبار إلى بدء اختبار جديد|لوحة المفاتيح: {0}|التالي: {0}|الإصبع: {0}|امسح حتى الخطأ ثم اضغط المفتاح الصحيح|ثبّت نص IME ثم اضغط مسافة منفصلة|استخدم تخطيط Windows المعروض؛ لا تتغير إعدادات النظام|مرتكزا السبابتين: {0} / {1} · الإبهامان للمسافة|ركّب الحرف بتخطيطك أو بطريقة الإدخال|فتح القائمة|الخيارات|اختيار",
 "رمادي|أسود|أزرق|أبيض|أصفر","1 · مفاتيح الارتكاز|2 · الصف الأوسط الأيسر|3 · الصف الأوسط الأيمن|4 · امتداد الصف الأوسط|5 · الصف العلوي|6 · الصف السفلي|7 · تدريب مختلط","الخنصر الأيسر|البنصر الأيسر|الوسطى اليسرى|السبابة اليسرى|السبابة اليمنى|الوسطى اليمنى|البنصر الأيمن|الخنصر الأيمن|الإبهام","مسافة|Tab|إدخال|مسح|Caps|Shift|Ctrl|AltGr");
 Add(6,"টাইপিং অনুশীলন|সময়|শব্দ|শিক্ষানবিশ|আবার শুরু|থিম|ভাষা|শব্দের লক্ষ্য|সময়সীমা|স্তর|সংখ্যা|যতিচিহ্ন|যতিচিহ্ন ও বিশেষ অক্ষর|চালু|বন্ধ|নিট WPM|নির্ভুলতা|অতিবাহিত|অবশিষ্ট|শব্দ|সম্পূর্ণ|সময় শেষ|প্রস্তুত হলে লিখুন|সঠিক|প্রত্যাশিত: {0}|লক্ষ্য: {0}|সে|ছোট করুন|বন্ধ করুন",
 "লেখা শুরু করুন · স্পেস দিয়ে শব্দ শেষ করুন|পরীক্ষার বিকল্প বদলালে নতুন পরীক্ষা শুরু হয়|কীবোর্ড: {0}|পরবর্তী: {0}|আঙুল: {0}|ভুল পর্যন্ত মুছুন, সঠিক কী চাপুন|IME লেখা নিশ্চিত করে আলাদা স্পেস চাপুন|দেখানো Windows বিন্যাস ব্যবহার করুন; সেটিং বদলায় না|তর্জনীর স্থান: {0} / {1} · স্পেসে বুড়ো আঙুল|কীবোর্ড বা IME দিয়ে অক্ষরটি লিখুন|তালিকা খুলুন|বিকল্প|বাছুন",
 "ধূসর|কালো|নীল|সাদা|হলুদ","1 · মূল কী|2 · বাঁ মধ্য সারি|3 · ডান মধ্য সারি|4 · মধ্য সারি বিস্তার|5 · ওপরের সারি|6 · নিচের সারি|7 · মিশ্র অনুশীলন","বাঁ কনিষ্ঠা|বাঁ অনামিকা|বাঁ মধ্যমা|বাঁ তর্জনী|ডান তর্জনী|ডান মধ্যমা|ডান অনামিকা|ডান কনিষ্ঠা|বুড়ো আঙুল","স্পেস|ট্যাব|এন্টার|মুছুন|ক্যাপস|Shift|Ctrl|AltGr");
 Add(7,"Prática de escrita|Tempo|Palavras|Iniciante|Reiniciar|Tema|Idioma|Meta de palavras|Duração|Nível|Números|Pontuação|Pontuação e caracteres especiais|Ligado|Desligado|PPM líquidas|Precisão|Decorrido|Restante|Palavras|Concluído|Tempo esgotado|Escreva quando quiser|Correto|Esperado: {0}|Meta: {0}|s|Minimizar|Fechar",
 "Comece a escrever · Termine com Espaço|Alterar as opções de teste inicia um novo teste|Teclado: {0}|Próxima: {0}|Dedo: {0}|Apague até ao erro e tente a tecla correta|Confirme o IME e prima outro Espaço|Use este teclado no Windows; nada é alterado|Âncoras dos indicadores: {0} / {1} · polegares no Espaço|Componha o caráter no teclado ou IME|Abrir lista|Opções|Escolher",
 "Cinzento|Preto|Azul|Branco|Amarelo","1 · Âncoras|2 · Base esquerda|3 · Base direita|4 · Extensão central|5 · Linha superior|6 · Linha inferior|7 · Prática mista","Mindinho esquerdo|Anelar esquerdo|Médio esquerdo|Indicador esquerdo|Indicador direito|Médio direito|Anelar direito|Mindinho direito|Polegar","Espaço|Tab|Enter|Apagar|Caps|Shift|Ctrl|AltGr");
 Add(8,"Тренировка печати|Время|Слова|Начальный|Заново|Тема|Язык|Цель по словам|Длительность|Уровень|Числа|Знаки|Пунктуация и символы|Вкл|Выкл|Чистая WPM|Точность|Прошло|Осталось|Слова|Готово|Время вышло|Начните, когда готовы|Верно|Ожидалось: {0}|Цель: {0}|с|Свернуть|Закрыть",
 "Начните печатать · Пробел завершает слово|Изменение параметров теста запускает новый тест|Раскладка: {0}|Следующая: {0}|Палец: {0}|Удалите до ошибки и нажмите верную клавишу|Подтвердите IME, затем нажмите отдельный пробел|Выберите эту раскладку Windows; настройки не меняются|Опоры указательных: {0} / {1} · большие на пробеле|Введите символ через раскладку или IME|Открыть список|Варианты|Выбрать",
 "Серая|Чёрная|Синяя|Белая|Жёлтая","1 · Опорные клавиши|2 · Слева в центре|3 · Справа в центре|4 · Центральный ряд|5 · Верхний ряд|6 · Нижний ряд|7 · Смешанная практика","Левый мизинец|Левый безымянный|Левый средний|Левый указательный|Правый указательный|Правый средний|Правый безымянный|Правый мизинец|Большой палец","Пробел|Tab|Ввод|Удалить|Caps|Shift|Ctrl|AltGr");
 Add(9,"ٹائپنگ مشق|وقت|الفاظ|ابتدائی|دوبارہ شروع|تھیم|زبان|الفاظ کا ہدف|دورانیہ|درجہ|اعداد|علامات|رموز اور خصوصی علامات|چالو|بند|خالص WPM|درستگی|گزرا وقت|باقی وقت|الفاظ|مکمل|وقت ختم|تیار ہوں تو لکھیں|درست|مطلوب: {0}|ہدف: {0}|سیکنڈ|چھوٹا کریں|بند کریں",
 "لکھنا شروع کریں · لفظ کے بعد اسپیس|ٹیسٹ کے اختیارات بدلنے سے نیا ٹیسٹ شروع ہوتا ہے|کی بورڈ: {0}|اگلی کلید: {0}|انگلی: {0}|غلطی تک مٹائیں، پھر درست کلید دبائیں|IME متن منظور کریں، پھر الگ اسپیس دبائیں|دکھایا Windows لے آؤٹ استعمال کریں؛ نظام نہیں بدلتا|شہادت کی جگہ: {0} / {1} · اسپیس پر انگوٹھے|حرف کی بورڈ یا IME سے بنائیں|فہرست کھولیں|اختیارات|منتخب کریں",
 "سرمئی|سیاہ|نیلا|سفید|پیلا","1 · بنیادی کلیدیں|2 · بائیں درمیانی قطار|3 · دائیں درمیانی قطار|4 · درمیانی پھیلاؤ|5 · اوپر کی قطار|6 · نیچے کی قطار|7 · ملی جلی مشق","بائیں چھوٹی انگلی|بائیں انگوٹھی کی انگلی|بائیں درمیانی انگلی|بائیں شہادت|دائیں شہادت|دائیں درمیانی انگلی|دائیں انگوٹھی کی انگلی|دائیں چھوٹی انگلی|انگوٹھا","اسپیس|Tab|انٹر|مٹائیں|Caps|Shift|Ctrl|AltGr");
 Add(10,"Latihan mengetik|Waktu|Kata|Pemula|Mulai ulang|Tema|Bahasa|Target kata|Durasi|Tingkat|Angka|Tanda baca|Tanda baca dan karakter khusus|Aktif|Nonaktif|WPM bersih|Akurasi|Berlalu|Tersisa|Kata|Selesai|Waktu habis|Mulai saat siap|Benar|Seharusnya: {0}|Target: {0}|d|Minimalkan|Tutup",
 "Mulai mengetik · Akhiri kata dengan Spasi|Perubahan opsi tes memulai tes baru|Tata letak: {0}|Berikutnya: {0}|Jari: {0}|Hapus sampai kesalahan, lalu tekan tombol benar|Konfirmasi IME, lalu tekan Spasi terpisah|Gunakan tata letak Windows ini; sistem tidak diubah|Patokan telunjuk: {0} / {1} · ibu jari di Spasi|Rangkai karakter dengan tata letak atau IME|Buka daftar|Pilihan|Pilih",
 "Abu-abu|Hitam|Biru|Putih|Kuning","1 · Tombol patokan|2 · Baris dasar kiri|3 · Baris dasar kanan|4 · Jangkauan tengah|5 · Baris atas|6 · Baris bawah|7 · Latihan campuran","Kelingking kiri|Jari manis kiri|Jari tengah kiri|Telunjuk kiri|Telunjuk kanan|Jari tengah kanan|Jari manis kanan|Kelingking kanan|Ibu jari","Spasi|Tab|Enter|Hapus|Caps|Shift|Ctrl|AltGr");
 Add(11,"Tipptraining|Zeit|Wörter|Anfänger|Neu starten|Thema|Sprache|Wortziel|Dauer|Stufe|Zahlen|Zeichen|Satz- und Sonderzeichen|Ein|Aus|Netto-WPM|Genauigkeit|Vergangen|Verbleibend|Wörter|Fertig|Zeit abgelaufen|Beginne, wenn du bereit bist|Richtig|Erwartet: {0}|Ziel: {0}|s|Minimieren|Schließen",
 "Tippen starten · Wort mit Leertaste beenden|Geänderte Testoptionen starten einen neuen Test|Belegung: {0}|Nächste Taste: {0}|Finger: {0}|Bis zum Fehler löschen und richtig weitertippen|IME bestätigen, dann eine eigene Leertaste|Diese Windows-Belegung verwenden; keine Systemänderung|Zeigefinger-Anker: {0} / {1} · Daumen auf Leertaste|Zeichen mit Belegung oder IME zusammensetzen|Liste öffnen|Optionen|Wählen",
 "Grau|Schwarz|Blau|Weiß|Gelb","1 · Ankertasten|2 · Linke Grundreihe|3 · Rechte Grundreihe|4 · Mittlere Reichweite|5 · Obere Reihe|6 · Untere Reihe|7 · Gemischtes Training","Linker kleiner Finger|Linker Ringfinger|Linker Mittelfinger|Linker Zeigefinger|Rechter Zeigefinger|Rechter Mittelfinger|Rechter Ringfinger|Rechter kleiner Finger|Daumen","Leertaste|Tab|Eingabe|Rücktaste|Caps|Umschalt|Strg|AltGr");
 Add(12,"タイピング練習|時間|単語|初級|やり直す|テーマ|言語|単語目標|制限時間|レベル|数字|記号|句読点と特殊記号|オン|オフ|正味 WPM|正確さ|経過|残り|単語|完了|時間終了|準備ができたら入力|正解|入力する文字：{0}|目標：{0}|秒|最小化|閉じる",
 "入力開始 · スペースで単語を完了|テストの条件を変更すると新しいテストが始まります|配列：{0}|次のキー：{0}|指：{0}|誤りまで削除して正しいキーを入力|IME を確定してから別のスペースを押す|表示の Windows 配列を使用；システム設定は変更しない|人差し指の基準：{0} / {1} · 親指はスペース|配列または IME で文字を組み立てる|一覧を開く|選択肢|選択",
 "灰色|黒|青|白|黄","1 · 基準キー|2 · ローマ字母音|3 · か行|4 · さ行|5 · た行|6 · な行とは行|7 · 日本語の単語","左小指|左薬指|左中指|左人差し指|右人差し指|右中指|右薬指|右小指|親指","空白|Tab|入力|削除|Caps|Shift|Ctrl|AltGr");
 Add(13,"ਟਾਈਪਿੰਗ ਅਭਿਆਸ|ਸਮਾਂ|ਸ਼ਬਦ|ਸ਼ੁਰੂਆਤੀ|ਮੁੜ ਸ਼ੁਰੂ|ਥੀਮ|ਭਾਸ਼ਾ|ਸ਼ਬਦ ਟੀਚਾ|ਮਿਆਦ|ਪੱਧਰ|ਅੰਕ|ਚਿੰਨ੍ਹ|ਵਿਸ਼ਰਾਮ ਅਤੇ ਖਾਸ ਚਿੰਨ੍ਹ|ਚਾਲੂ|ਬੰਦ|ਸ਼ੁੱਧ WPM|ਸ਼ੁੱਧਤਾ|ਬੀਤਿਆ|ਬਾਕੀ|ਸ਼ਬਦ|ਪੂਰਾ|ਸਮਾਂ ਮੁੱਕਿਆ|ਤਿਆਰ ਹੋ ਕੇ ਲਿਖੋ|ਸਹੀ|ਉਮੀਦ: {0}|ਟੀਚਾ: {0}|ਸਕਿੰਟ|ਛੋਟਾ ਕਰੋ|ਬੰਦ ਕਰੋ",
 "ਲਿਖਣਾ ਸ਼ੁਰੂ ਕਰੋ · ਸ਼ਬਦ ਪਿੱਛੋਂ ਸਪੇਸ|ਟੈਸਟ ਦੀਆਂ ਚੋਣਾਂ ਬਦਲਣ ਨਾਲ ਨਵਾਂ ਟੈਸਟ ਸ਼ੁਰੂ ਹੁੰਦਾ ਹੈ|ਕੀਬੋਰਡ: {0}|ਅਗਲੀ ਕੁੰਜੀ: {0}|ਉਂਗਲ: {0}|ਗਲਤੀ ਤੱਕ ਮਿਟਾਓ ਤੇ ਸਹੀ ਕੁੰਜੀ ਦਬਾਓ|IME ਪੱਕਾ ਕਰੋ ਫਿਰ ਵੱਖਰੀ ਸਪੇਸ ਦਬਾਓ|ਦਿੱਤਾ Windows ਖਾਕਾ ਵਰਤੋ; ਸਿਸਟਮ ਨਹੀਂ ਬਦਲਦਾ|ਤਰਜਨੀ ਦੇ ਆਧਾਰ: {0} / {1} · ਸਪੇਸ ਉੱਤੇ ਅੰਗੂਠੇ|ਅੱਖਰ ਕੀਬੋਰਡ ਜਾਂ IME ਨਾਲ ਬਣਾਓ|ਸੂਚੀ ਖੋਲ੍ਹੋ|ਚੋਣਾਂ|ਚੁਣੋ",
 "ਸਲੇਟੀ|ਕਾਲਾ|ਨੀਲਾ|ਚਿੱਟਾ|ਪੀਲਾ","1 · ਆਧਾਰ ਕੁੰਜੀਆਂ|2 · ਖੱਬੀ ਵਿਚਲੀ ਕਤਾਰ|3 · ਸੱਜੀ ਵਿਚਲੀ ਕਤਾਰ|4 · ਵਿਚਲੀ ਪਹੁੰਚ|5 · ਉੱਪਰਲੀ ਕਤਾਰ|6 · ਹੇਠਲੀ ਕਤਾਰ|7 · ਮਿਲਿਆ ਅਭਿਆਸ","ਖੱਬੀ ਛੋਟੀ ਉਂਗਲ|ਖੱਬੀ ਅਨਾਮਿਕਾ|ਖੱਬੀ ਵਿਚਲੀ ਉਂਗਲ|ਖੱਬੀ ਤਰਜਨੀ|ਸੱਜੀ ਤਰਜਨੀ|ਸੱਜੀ ਵਿਚਲੀ ਉਂਗਲ|ਸੱਜੀ ਅਨਾਮਿਕਾ|ਸੱਜੀ ਛੋਟੀ ਉਂਗਲ|ਅੰਗੂਠਾ","ਸਪੇਸ|Tab|ਐਂਟਰ|ਮਿਟਾਓ|Caps|Shift|Ctrl|AltGr");
 Add(14,"ٽائپنگ مشق|وقت|لفظ|شروعاتي|ٻيهر شروع|ٿيم|ٻولي|لفظن جو هدف|مدت|سطح|انگ|نشانيون|بيهڪ ۽ خاص نشانيون|چالو|بند|خالص WPM|درستگي|گذريل|باقي|لفظ|مڪمل|وقت پورو|تيار ٿي لکو|صحيح|گهربل: {0}|هدف: {0}|سيڪنڊ|ننڍو ڪريو|بند ڪريو",
 "لکڻ شروع ڪريو · لفظ کان پوءِ اسپيس|ٽيسٽ جون چونڊون بدلائڻ سان نئون ٽيسٽ شروع ٿئي ٿو|ڪيبورڊ: {0}|اڳيون بٽڻ: {0}|آڱر: {0}|غلطي تائين مٽايو، پوءِ صحيح بٽڻ دٻايو|IME متن پڪو ڪريو، پوءِ الڳ اسپيس دٻايو|ڏيکاريل Windows ترتيب استعمال ڪريو؛ نظام نٿو بدلي|اشاري آڱرين جا هنڌ: {0} / {1} · آڱوٺا اسپيس تي|اکر ڪيبورڊ يا IME سان ٺاهيو|فهرست کوليو|چونڊون|چونڊيو",
 "ڀورو|ڪارو|نيرو|اڇو|پيلو","1 · بنيادي بٽڻ|2 · کاٻي وچين قطار|3 · ساڄي وچين قطار|4 · وچين پهچ|5 · مٿين قطار|6 · هيٺين قطار|7 · گڏيل مشق","کاٻي ننڍي آڱر|کاٻي منڊي واري آڱر|کاٻي وچين آڱر|کاٻي اشاري آڱر|ساڄي اشاري آڱر|ساڄي وچين آڱر|ساڄي منڊي واري آڱر|ساڄي ننڍي آڱر|آڱوٺو","اسپيس|Tab|داخل|مٽايو|Caps|Shift|Ctrl|AltGr");
 Add(15,"Yazma pratiği|Süre|Kelimeler|Başlangıç|Yeniden başla|Tema|Dil|Kelime hedefi|Süre|Seviye|Sayılar|Noktalama|Noktalama ve özel karakterler|Açık|Kapalı|Net WPM|Doğruluk|Geçen|Kalan|Kelime|Tamamlandı|Süre doldu|Hazır olduğunda yazmaya başla|Doğru|Beklenen: {0}|Hedef: {0}|sn|Küçült|Kapat",
 "İlk harfle başla · Kelimeyi boşlukla tamamla|Test seçenekleri değişince yeni test başlar|Düzen: {0}|Sıradaki: {0}|Parmak: {0}|Hataya kadar sil; aynı doğru tuşu yeniden dene|IME metnini onayla, sonra ayrı bir boşluk bas|Windows'ta bu düzeni seç; sistem ayarları değişmez|İşaret parmağı yerleri: {0} / {1} · başparmaklar boşlukta|Karakteri kendi düzenin veya IME ile oluştur|Listeyi aç|Seçenekler|Seç",
 "Gri|Siyah|Mavi|Beyaz|Sarı","1 · İşaret ve boşluk|2 · Sol el orta sıra|3 · Sağ el orta sıra|4 · Orta sırada erişim|5 · Üst sıra|6 · Alt sıra|7 · Karışık çalışma","Sol serçe|Sol yüzük|Sol orta|Sol işaret|Sağ işaret|Sağ orta|Sağ yüzük|Sağ serçe|Başparmak","Boşluk|Tab|Enter|Sil|Caps|Shift|Ctrl|AltGr");
 var focusModeNames = new[] {
     "Focus mode", "专注模式", "फ़ोकस मोड", "Modo de concentración", "Mode concentration", "وضع التركيز", "ফোকাস মোড", "Modo de foco",
     "Режим фокусировки", "توجہ موڈ", "Mode fokus", "Fokusmodus", "集中モード", "ਫੋਕਸ ਮੋਡ", "ڌيان وارو موڊ", "Odak Modu"
 };
 for (int i = 0; i < focusModeNames.Length; i++) All[i].values.Add("FocusMode", focusModeNames[i]);
 var preferenceRows = new[] {
     "Settings|Text size|Small|Standard|Large|On-screen keyboard|Live counters|Cancel|Save|Settings took effect for this session but could not be saved.",
     "设置|文字大小|小|标准|大|屏幕键盘|实时统计|取消|保存|设置仅在本次使用中生效，无法保存。",
     "सेटिंग्स|टेक्स्ट का आकार|छोटा|सामान्य|बड़ा|स्क्रीन कीबोर्ड|लाइव आँकड़े|रद्द करें|सहेजें|सेटिंग्स इस सत्र पर लागू हैं, लेकिन सहेजी नहीं जा सकीं।",
     "Ajustes|Tamaño del texto|Pequeño|Estándar|Grande|Teclado en pantalla|Contadores en directo|Cancelar|Guardar|Los ajustes se aplicaron en esta sesión, pero no pudieron guardarse.",
     "Paramètres|Taille du texte|Petite|Standard|Grande|Clavier à l’écran|Compteurs en direct|Annuler|Enregistrer|Les paramètres sont appliqués pour cette session, mais n’ont pas pu être enregistrés.",
     "الإعدادات|حجم النص|صغير|افتراضي|كبير|لوحة المفاتيح على الشاشة|الإحصاءات المباشرة|إلغاء|حفظ|طُبقت الإعدادات لهذه الجلسة وتعذر حفظها.",
     "সেটিংস|লেখার আকার|ছোট|সাধারণ|বড়|পর্দার কীবোর্ড|সরাসরি পরিসংখ্যান|বাতিল|সংরক্ষণ|এই সেশনে সেটিংস কার্যকর হয়েছে, কিন্তু সংরক্ষণ করা যায়নি।",
     "Definições|Tamanho do texto|Pequeno|Padrão|Grande|Teclado no ecrã|Contadores em tempo real|Cancelar|Guardar|As definições foram aplicadas nesta sessão, mas não foi possível guardá-las.",
     "Настройки|Размер текста|Мелкий|Стандартный|Крупный|Экранная клавиатура|Текущие показатели|Отмена|Сохранить|Настройки применены в этом сеансе, но их не удалось сохранить.",
     "ترتیبات|متن کا سائز|چھوٹا|معیاری|بڑا|آن اسکرین کی بورڈ|براہ راست اعداد و شمار|منسوخ|محفوظ کریں|ترتیبات اس سیشن میں لاگو ہو گئیں مگر محفوظ نہیں ہو سکیں۔",
     "Pengaturan|Ukuran teks|Kecil|Standar|Besar|Papan ketik di layar|Statistik langsung|Batal|Simpan|Pengaturan diterapkan untuk sesi ini, tetapi tidak dapat disimpan.",
     "Einstellungen|Textgröße|Klein|Standard|Groß|Bildschirmtastatur|Live-Anzeigen|Abbrechen|Speichern|Die Einstellungen gelten für diese Sitzung und konnten nicht gespeichert werden.",
     "設定|文字サイズ|小|標準|大|画面キーボード|リアルタイム統計|キャンセル|保存|このセッションには適用されましたが、設定を保存できませんでした。",
     "ਸੈਟਿੰਗਾਂ|ਲਿਖਤ ਦਾ ਆਕਾਰ|ਛੋਟਾ|ਮਿਆਰੀ|ਵੱਡਾ|ਸਕਰੀਨ ਕੀਬੋਰਡ|ਲਾਈਵ ਅੰਕੜੇ|ਰੱਦ ਕਰੋ|ਸੰਭਾਲੋ|ਸੈਟਿੰਗਾਂ ਇਸ ਸੈਸ਼ਨ ਲਈ ਲਾਗੂ ਹਨ ਪਰ ਸੰਭਾਲੀਆਂ ਨਹੀਂ ਜਾ ਸਕੀਆਂ।",
     "سيٽنگون|لکت جي ماپ|ننڍي|معياري|وڏي|اسڪرين ڪيبورڊ|هلندڙ انگ اکر|رد ڪريو|محفوظ ڪريو|سيٽنگون هن سيشن لاءِ لاڳو ٿيون، پر محفوظ نه ٿي سگهيون۔",
     "Ayarlar|Yazı boyutu|Küçük|Standart|Büyük|Ekran klavyesi|Canlı sayaçlar|Vazgeç|Kaydet|Ayarlar bu oturumda uygulandı ancak kaydedilemedi."
 };
 for(int i=0;i<preferenceRows.Length;i++) All[i].Group("Preferences|TextSize|TextSmall|TextStandard|TextLarge|ScreenKeyboard|LiveStats|Cancel|Save|SaveSettingsFailed",preferenceRows[i]);
 var mistakeRows = new[] {
     "Words you missed ({0})|Retry missed words|Review missed words",
     "错词（{0}）|重练错词|错词练习",
     "गलत लिखे शब्द ({0})|गलत शब्द दोहराएँ|गलत शब्दों का अभ्यास",
     "Palabras falladas ({0})|Repetir palabras falladas|Práctica de errores",
     "Mots manqués ({0})|Reprendre les mots manqués|Entraînement sur les erreurs",
     "الكلمات المكتوبة خطأ ({0})|أعد تدريب الكلمات الخاطئة|تدريب على الأخطاء",
     "ভুল লেখা শব্দ ({0})|ভুল শব্দ আবার লিখুন|ভুল শব্দের অনুশীলন",
     "Palavras com erros ({0})|Repetir palavras com erros|Prática de erros",
     "Слова с ошибками ({0})|Повторить слова с ошибками|Работа над ошибками",
     "غلط لکھے گئے الفاظ ({0})|غلط الفاظ دوبارہ لکھیں|غلط الفاظ کی مشق",
     "Kata yang salah ({0})|Ulangi kata yang salah|Latihan kata yang salah",
     "Falsch getippte Wörter ({0})|Falsche Wörter wiederholen|Fehler nachüben",
     "間違えた単語（{0}）|間違えた単語を再練習|間違い練習",
     "ਗ਼ਲਤ ਲਿਖੇ ਸ਼ਬਦ ({0})|ਗ਼ਲਤ ਸ਼ਬਦ ਦੁਹਰਾਓ|ਗ਼ਲਤ ਸ਼ਬਦਾਂ ਦਾ ਅਭਿਆਸ",
     "غلط لکيل لفظ ({0})|غلط لفظ ٻيهر لکو|غلط لفظن جي مشق",
     "Yanlış yazılan kelimeler ({0})|Yanlışları tekrar et|Yanlış kelime alıştırması"
 };
 for(int i=0;i<mistakeRows.Length;i++) All[i].Group("MistakesHeading|RetryMistakes|MistakePractice",mistakeRows[i]);
 var resultRows = new[] {
     "History|Recent tests|Personal records|Review rounds|Date|Test type|Raw WPM|Burst WPM|Errors|No results yet",
     "历史记录|最近测试|个人纪录|错词练习|日期|测试类型|原始速度|瞬时速度|错误|暂无结果",
     "इतिहास|हाल के टेस्ट|व्यक्तिगत रिकॉर्ड|दोहराव सत्र|तारीख|टेस्ट का प्रकार|कच्ची WPM|तात्कालिक WPM|गलतियाँ|अभी कोई परिणाम नहीं",
     "Historial|Pruebas recientes|Récords personales|Prácticas de errores|Fecha|Tipo de prueba|PPM brutas|Velocidad instantánea|Errores|Aún no hay resultados",
     "Historique|Tests récents|Records personnels|Tours de révision|Date|Type de test|MPM bruts|Vitesse instantanée|Erreurs|Aucun résultat pour le moment",
     "السجل|الاختبارات الأخيرة|الأرقام الشخصية|جولات المراجعة|التاريخ|نوع الاختبار|السرعة الخام|السرعة اللحظية|الأخطاء|لا توجد نتائج بعد",
     "ইতিহাস|সাম্প্রতিক পরীক্ষা|ব্যক্তিগত রেকর্ড|পুনরাভ্যাস|তারিখ|পরীক্ষার ধরন|মোট গতি|তাৎক্ষণিক গতি|ভুল|এখনও ফলাফল নেই",
     "Histórico|Testes recentes|Recordes pessoais|Rondas de revisão|Data|Tipo de teste|PPM brutas|Velocidade instantânea|Erros|Ainda sem resultados",
     "История|Последние тесты|Личные рекорды|Повторения|Дата|Тип теста|Сырая WPM|Мгновенная WPM|Ошибки|Пока нет результатов",
     "ریکارڈ|حالیہ ٹیسٹ|ذاتی ریکارڈ|دہرائی کی مشقیں|تاریخ|ٹیسٹ کی قسم|خام رفتار|لمحاتی رفتار|غلطیاں|ابھی کوئی نتیجہ نہیں",
     "Riwayat|Tes terbaru|Rekor pribadi|Latihan ulang|Tanggal|Jenis tes|WPM mentah|WPM sesaat|Kesalahan|Belum ada hasil",
     "Verlauf|Letzte Tests|Persönliche Rekorde|Wiederholungen|Datum|Testart|Rohe WPM|Momentane WPM|Fehler|Noch keine Ergebnisse",
     "履歴|最近のテスト|自己記録|復習ラウンド|日付|テストの種類|総WPM|瞬間WPM|ミス|結果はまだありません",
     "ਇਤਿਹਾਸ|ਤਾਜ਼ਾ ਟੈਸਟ|ਨਿੱਜੀ ਰਿਕਾਰਡ|ਦੁਹਰਾਈ ਦੇ ਦੌਰ|ਤਾਰੀਖ਼|ਟੈਸਟ ਦੀ ਕਿਸਮ|ਕੁੱਲ WPM|ਤੁਰੰਤ WPM|ਗ਼ਲਤੀਆਂ|ਹਾਲੇ ਕੋਈ ਨਤੀਜਾ ਨਹੀਂ",
     "تاريخ|تازا ٽيسٽ|ذاتي رڪارڊ|ٻيهر مشق جا دور|تاريخ|ٽيسٽ جو قسم|خام رفتار|لمحي جي رفتار|غلطيون|اڃا ڪو نتيجو ناهي",
     "Geçmiş|Son testler|Kişisel rekorlar|Tekrar turları|Tarih|Test türü|Ham WPM|Anlık WPM|Hatalar|Henüz sonuç yok"
 };
 for(int i=0;i<resultRows.Length;i++) All[i].Group("History|RecentRuns|Records|ReviewRuns|Date|TestType|RawSpeed|BurstSpeed|Errors|NoResults",resultRows[i]);
 }
}
