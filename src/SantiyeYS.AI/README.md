# SantiyeYS.AI

Gemini REST istemcisi ve API anahtarı olmadan çalışan Fake sağlayıcı, şantiye asistanının sohbet ve rapor taslağı işlevlerini sunar. Sohbet yönlendirmesi önce yedi kategoriden seçim yapar, sonra yalnızca seçilen kategorilerin 35 salt okunur whitelist fonksiyonunu ve parametre şemalarını modele gösterir. Fonksiyonlar aktif şantiye kapsamındadır; şantiye karşılaştırma sorgusu isteğe bağlı olarak tüm şantiyeleri kapsayabilir. Fonksiyon sonuçları en fazla 50 satırdır ve kişisel veriler filtrelenir. Ham SQL üretimi veya çalıştırımı yoktur; sohbet geçmişinden yalnızca aynı kullanıcı ve şantiyeye ait son altı mesaj kullanılır.

Gemini anahtarı yalnızca `user-secrets` ya da `appsettings.Development.json` üzerinden sağlanmalıdır. Şantiye kapsamlı sohbet geçmişi için `AddAiChatProjectScope` veritabanı migration'ı uygulanmalıdır.
