import type en from '../en'
import common from './common'
import ui from './ui'
import nav from './nav'
import trips from './trips'
import schedule from './schedule'
import activity from './activity'
import stay from './stay'
import overview from './overview'
import checklist from './checklist'
import planner from './planner'
import auth from './auth'
import sharing from './sharing'
import errors from './errors'

export default {
  common,
  ui,
  nav,
  trips,
  schedule,
  activity,
  stay,
  overview,
  checklist,
  planner,
  auth,
  sharing,
  errors,
} satisfies typeof en
