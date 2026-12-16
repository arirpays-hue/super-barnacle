# Metal Slug C# — Android APK Edition (.NET 8 Android + MonoGame)

פרויקט C# מלא המוכן לקימפול אוטומטי ל-**Android APK חתום** דרך **GitHub Actions** (`.github/workflows/build-apk.yml`).

## מה הותאם לאנדרואיד?
- **`.NET 8 Android` + `MonoGame.Framework.Android 3.8.4.1`**: מוגדר ב-`MetalSlugAndroid.csproj` ו-`AndroidManifest.xml` (כולל `Exported = true` לאנדרואיד 12–15 ומצב מסך מלא Landscape).
- **שליטת מולטי-טאץ' מובנית (`Engine/InputState.cs`)**: ג'ויסטיק וירטואלי 8-כיווני בצד שמאל + כפתורי ארקייד `FIRE`, `JUMP`, `BOMB` בצד ימין, והתאמה אוטומטית לכל יחס מסך בלי פסים שחורים.
- **טעינת ספרייטים מתוך ה-APK (`Engine/SpriteAtlasManager.cs`)**: טוען את 5 תמונות ה-Nano Banana מתיקיית `Assets/` דרך `Android.Content.Res.AssetManager`, חותך אוטומטית את כל הפריימים ומנקה רקע לבן.
- **בנייה וחתימה אוטומטית ב-GitHub Actions**: בכל Push ל-`main` (או הרצה ידנית בלשונית Actions) מתקמפל קובץ `MetalSlugCSharp-Signed.apk` שניתן להוריד מ-Artifacts ולהתקין ישירות בטלפון.
