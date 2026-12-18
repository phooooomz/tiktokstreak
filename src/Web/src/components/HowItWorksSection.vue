<script setup lang="ts">
import { howItWorks } from '@/data/screenshots'
</script>

<template>
  <section id="how" class="border-t border-line py-24 md:py-32">
    <div class="mx-auto max-w-6xl px-5 sm:px-8">
      <h2 class="text-3xl font-semibold leading-snug sm:text-4xl">4 ขั้นตอน แล้วปล่อยให้ระบบทำงาน</h2>

      <ol class="mt-16 grid gap-12 sm:grid-cols-2 lg:grid-cols-4 lg:gap-8">
        <li v-for="step in howItWorks" :key="step.number" class="flex flex-col">
          <span class="text-5xl font-light text-action">{{ step.number }}</span>
          <h3 class="mt-4 text-xl font-medium">{{ step.title }}</h3>
          <p class="mt-2 text-[15px] text-mute">{{ step.description }}</p>
          <div class="mt-6 w-[150px] overflow-hidden rounded-[1.5rem] border border-line bg-surface p-1">
            <img :src="step.image" :alt="step.alt" loading="lazy" class="aspect-[9/19.5] w-full rounded-[1.2rem] object-cover" />
          </div>
        </li>
      </ol>
    </div>
  </section>
</template>
