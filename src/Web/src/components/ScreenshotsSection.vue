<script setup lang="ts">
import { screenshots } from '@/data/screenshots'
</script>

<template>
  <section id="screenshots" class="border-t border-line py-24 md:py-32">
    <div class="mx-auto max-w-6xl px-5 sm:px-8">
      <h2 class="text-3xl font-semibold leading-snug sm:text-4xl">หน้าตาในแอป</h2>
      <p class="mt-4 max-w-2xl text-lg text-mute">
        แดชบอร์ด รายชื่อเพื่อน การตั้งค่า และประวัติการทำงาน ครบในที่เดียว
      </p>
    </div>

    <div class="scroll-rail mt-14 flex snap-x snap-mandatory gap-8 overflow-x-auto px-5 pb-8 sm:px-[max(2rem,calc((100vw-72rem)/2+2rem))]">
      <figure v-for="shot in screenshots" :key="shot.src" class="w-[210px] shrink-0 snap-start sm:w-[240px]">
        <div class="overflow-hidden rounded-[2rem] border border-line bg-surface p-1.5">
          <img :src="shot.src" :alt="shot.alt" loading="lazy" class="aspect-[9/19.5] w-full rounded-[1.5rem] object-cover" />
        </div>
        <figcaption class="mt-4 text-sm text-mute">{{ shot.caption }}</figcaption>
      </figure>
    </div>
  </section>
</template>
