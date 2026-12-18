<script setup lang="ts">
import { features } from '@/data/features'
</script>

<template>
  <section id="features" class="border-t border-line py-24 md:py-32">
    <div class="mx-auto grid max-w-6xl gap-12 px-5 sm:px-8 lg:grid-cols-[1fr_1.6fr] lg:gap-20">
      <div class="lg:sticky lg:top-28 lg:self-start">
        <h2 class="text-3xl font-semibold leading-snug sm:text-4xl">
          ออกแบบมาให้สตรีคไม่หลุดช่วง
        </h2>
        <p class="mt-4 text-lg text-mute">
          มีเฉพาะสิ่งที่จำเป็นต่อการรักษาสตรีค ไม่มีส่วนเกินที่ไม่ได้ใช้
        </p>
      </div>

      <ul class="divide-y divide-line border-y border-line">
        <li v-for="feature in features" :key="feature.title" class="grid gap-2 py-7 sm:grid-cols-[13rem_1fr] sm:gap-8">
          <h3 class="text-lg font-medium">{{ feature.title }}</h3>
          <p class="text-[15px] text-mute">{{ feature.description }}</p>
        </li>
      </ul>
    </div>
  </section>
</template>
