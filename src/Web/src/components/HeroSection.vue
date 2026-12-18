<script setup lang="ts">
import { APK_URL, REPO_URL } from '@/data/links'

// สัปดาห์ตัวอย่าง: done = ส่งแล้ว, ค่า false คือวันนี้ที่ยังรอส่ง
const week = [
  { day: 'จ', done: true },
  { day: 'อ', done: true },
  { day: 'พ', done: true },
  { day: 'พฤ', done: true },
  { day: 'ศ', done: true },
  { day: 'ส', done: true },
  { day: 'อา', done: false }
]
const sentCount = week.filter((d) => d.done).length
</script>

<template>
  <section id="top" class="mx-auto grid max-w-6xl items-center gap-16 px-5 pb-24 pt-14 sm:px-8 lg:grid-cols-[1.15fr_1fr] lg:pt-24">
    <div>
      <p class="inline-flex items-center gap-2 text-sm text-mute">
        <span class="h-2 w-2 rounded-full bg-moss" aria-hidden="true" />
        ฟรี โอเพนซอร์ส สำหรับ Android
      </p>

      <h1 class="mt-5 text-4xl font-semibold leading-[1.3] sm:text-6xl">
        สตรีคไม่หาย
        <br class="hidden sm:block" />
        แม้คุณจะลืม
      </h1>

      <p class="mt-6 max-w-xl text-lg text-mute">
        Streak Saver ทำงานอยู่เบื้องหลังและส่งข้อความสตรีคให้เพื่อนของคุณตามเวลาที่ตั้งไว้ทุกวัน
        ถ้าสัญญาณหลุดหรือแบตเตอรี่ใกล้หมด แอปจะลองใหม่ให้เอง
      </p>

      <div class="mt-9 flex flex-wrap items-center gap-3">
        <a
          :href="APK_URL"
          class="rounded-xl bg-action px-6 py-3 text-base font-medium text-action-ink transition hover:opacity-90"
        >
          ดาวน์โหลด APK
        </a>
        <a
          v-if="REPO_URL !== '#'"
          :href="REPO_URL"
          target="_blank"
          rel="noopener"
          class="rounded-xl border border-line px-6 py-3 text-base font-medium transition hover:border-ink"
        >
          ดูซอร์สโค้ด
        </a>
      </div>

      <p class="mt-5 text-sm text-mute">ต้องใช้ Android 7.0 ขึ้นไป · ติดตั้งจากไฟล์ APK โดยตรง</p>
    </div>

    <!-- ตัวอย่างสัปดาห์สตรีค -->
    <figure
      class="rounded-3xl border border-line bg-surface p-7 sm:p-9"
      aria-label="ตัวอย่างการส่งสตรีคในหนึ่งสัปดาห์"
    >
      <div class="flex items-baseline justify-between">
        <figcaption class="text-lg font-medium">สัปดาห์นี้</figcaption>
        <span class="text-sm text-mute">ส่งแล้ว {{ sentCount }} จาก {{ week.length }} วัน</span>
      </div>

      <div class="mt-8 flex h-44 items-end justify-between gap-2.5 sm:gap-3">
        <div v-for="(d, i) in week" :key="d.day" class="flex h-full flex-1 flex-col items-center gap-3">
          <div class="flex w-full flex-1 items-end">
            <div
              v-if="d.done"
              class="rise w-full rounded-full bg-action"
              :style="{ '--i': i, height: '100%' }"
            />
            <div
              v-else
              class="w-full rounded-full border-2 border-dashed border-line"
              style="height: 100%"
            />
          </div>
          <span class="text-sm" :class="d.done ? 'text-ink' : 'text-mute'">{{ d.day }}</span>
        </div>
      </div>

      <p class="mt-8 border-t border-line pt-5 text-[15px] text-mute">
        รอบถัดไปจะส่งอัตโนมัติ ไม่ต้องทำอะไรเพิ่ม
      </p>
    </figure>
  </section>
</template>
