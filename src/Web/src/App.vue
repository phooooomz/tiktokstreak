<script setup lang="ts">
import SiteHeader from '@/components/SiteHeader.vue'
import HeroSection from '@/components/HeroSection.vue'
import FeaturesSection from '@/components/FeaturesSection.vue'
import ScreenshotsSection from '@/components/ScreenshotsSection.vue'
import HowItWorksSection from '@/components/HowItWorksSection.vue'
import PrivacySection from '@/components/PrivacySection.vue'
import FinalCtaSection from '@/components/FinalCtaSection.vue'
import SiteFooter from '@/components/SiteFooter.vue'
</script>

<template>
  <a
    href="#main"
    class="sr-only focus:not-sr-only focus:fixed focus:left-4 focus:top-4 focus:z-50 focus:rounded-md focus:bg-action focus:px-4 focus:py-2 focus:text-action-ink"
  >
    ข้ามไปยังเนื้อหา
  </a>
  <SiteHeader />
  <main id="main">
    <HeroSection />
    <FeaturesSection />
    <ScreenshotsSection />
    <HowItWorksSection />
    <PrivacySection />
    <FinalCtaSection />
  </main>
  <SiteFooter />
</template>
