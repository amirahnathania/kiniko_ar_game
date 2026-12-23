using System;
using UnityEngine;

namespace Kiniko.Gameplay
{
    // Model soal dipisah dari gameplay agar sumber data nantinya
    // dapat diganti dengan hasil API website.
    public sealed class BubbleGrabQuestion
    {
        public readonly string Pertanyaan;
        public readonly string[] Jawaban;
        public readonly int IndeksBenar;
        public readonly Sprite Gambar;

        public BubbleGrabQuestion(string pertanyaan,
            string jawaban1, string jawaban2, string jawaban3, string jawaban4,
            int indeksBenar, Sprite gambar = null)
        {
            if (indeksBenar < 0 || indeksBenar > 3)
                throw new ArgumentOutOfRangeException(nameof(indeksBenar));

            Pertanyaan = pertanyaan;
            Jawaban = new[] { jawaban1, jawaban2, jawaban3, jawaban4 };
            IndeksBenar = indeksBenar;
            Gambar = gambar;
        }
    }

    // DATA HARDCODED UNTUK PROTOTYPE. Ganti dengan API saat sudah siap.
    public static class BubbleGrabDemoQuestions
    {
        public static BubbleGrabQuestion[] BuatSoal()
        {
            return new[]
            {
                new BubbleGrabQuestion(
                    "Apa fungsi paru-paru?",
                    "Melihat", "Bernapas", "Melompat", "Mendengar", 1),

                new BubbleGrabQuestion(
                    "Indra apa yang digunakan untuk mencium bau?",
                    "Hidung", "Mata", "Telinga", "Lidah", 0),

                new BubbleGrabQuestion(
                    "Berapakah hasil dari 5 + 3?",
                    "7", "9", "6", "8", 3),

                new BubbleGrabQuestion(
                    "Hewan mana yang hidup di air?",
                    "Ayam", "Kucing", "Ikan", "Kelinci", 2),

                new BubbleGrabQuestion(
                    "Bagian tubuh apa yang digunakan untuk melihat?",
                    "Lidah", "Mata", "Hidung", "Telinga", 1)
            };
        }
    }
}