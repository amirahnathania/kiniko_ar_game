using UnityEngine;

namespace Kiniko.Gameplay
{
    // Bentuk data soal. Nanti dapat dipakai kembali oleh data dari website.
    public sealed class MoveAndJumpQuestion
    {
        public readonly string Pertanyaan;
        public readonly string Jawaban1;
        public readonly string Jawaban2;
        public readonly int IndeksBenar; // 0 = Jawaban1, 1 = Jawaban2
        public readonly Sprite Gambar;
        public readonly Sprite GambarJawaban1;
        public readonly Sprite GambarJawaban2;
        public readonly int TimeDuration;

        public MoveAndJumpQuestion(string pertanyaan, string jawaban1,
            string jawaban2, int indeksBenar, Sprite gambar = null,
            int timeDuration = 60, Sprite gambarJawaban1 = null,
            Sprite gambarJawaban2 = null)
        {
            Pertanyaan = pertanyaan;
            Jawaban1 = jawaban1;
            Jawaban2 = jawaban2;
            IndeksBenar = indeksBenar;
            Gambar = gambar;
            TimeDuration = timeDuration;
            GambarJawaban1 = gambarJawaban1;
            GambarJawaban2 = gambarJawaban2;
        }
    }

    // DATA DEMO SAJA. Sumber ini diganti saat API website sudah tersedia.
    public static class MoveAndJumpDemoQuestions
    {
        public static MoveAndJumpQuestion[] BuatSoal(Sprite gambarHidung = null)
        {
            return new[]
            {
                new MoveAndJumpQuestion(
                    gambarHidung == null ? "Indra apa yang digunakan untuk mencium bau?"
                        : "Apakah nama indra pada gambar di atas?",
                    "Hidung", "Mata", 0, gambarHidung),
                new MoveAndJumpQuestion(
                    "Indra apa yang digunakan untuk mendengar?",
                    "Telinga", "Lidah", 0),
                new MoveAndJumpQuestion(
                    "Berapakah hasil dari 5 + 3?",
                    "7", "8", 1),
                new MoveAndJumpQuestion(
                    "Hewan mana yang hidup di air?",
                    "Kucing", "Ikan", 1),
                new MoveAndJumpQuestion(
                    "Bagian tubuh apa yang digunakan untuk melihat?",
                    "Mata", "Hidung", 0)
            };
        }
    }
}
