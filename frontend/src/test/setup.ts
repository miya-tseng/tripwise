import { config } from '@vue/test-utils'
import { i18n } from '@/i18n'

i18n.global.locale.value = 'en'
config.global.plugins = [...config.global.plugins, i18n]
