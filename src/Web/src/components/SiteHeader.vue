<script setup lang="ts">
import { APK_URL, REPO_URL } from '@/data/links'

const iconUrl = `${import.meta.env.BASE_URL}imgs/icon.png`
</script>

<template>
  <header class="sticky top-0 z-40 border-b border-line bg-paper/90 backdrop-blur">
    <div class="mx-auto flex max-w-6xl items-center justify-between gap-4 px-5 py-3 sm:px-8">
      <a href="#top" class="flex items-center gap-2.5">
        <img :src="iconUrl" alt="" width="32" height="32" class="h-8 w-8 rounded-lg" />
        <span class="text-lg font-semibold">Streak Saver</span>
      </a>

      <nav aria-label="เมนูหลัก" class="hidden items-center gap-7 text-[15px] text-mute md:flex">
        <a href="#features" class="transition hover:text-ink">ฟีเจอร์</a>
        <a href="#screenshots" class="transition hover:text-ink">หน้าจอ</a>
        <a href="#how" class="transition hover:text-ink">วิธีใช้</a>
        <a href="#privacy" class="transition hover:text-ink">ความเป็นส่วนตัว</a>
      </nav>

      <div class="flex items-center gap-2">
        <a
          v-if="REPO_URL !== '#'"
          :href="REPO_URL"
          target="_blank"
          rel="noopener"
          class="hidden rounded-lg px-3 py-2 text-[15px] text-mute transition hover:text-ink sm:inline-block"
        >
          ซอร์สโค้ด
        </a>
        <a
          :href="APK_URL"
          class="rounded-lg bg-action px-4 py-2 text-[15px] font-medium text-action-ink transition hover:opacity-90"
        >
          ดาวน์โหลด
        </a>
      </div>
    </div>
  </header>
</template>
